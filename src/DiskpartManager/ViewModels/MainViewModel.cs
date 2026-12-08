using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using DiskpartManager.Core.Models;
using DiskpartManager.Core.Output;
using DiskpartManager.Core.Safety;
using DiskpartManager.Core.Scripting;
using DiskpartManager.Services;

namespace DiskpartManager.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly StorageQueryService _storage;
    private readonly DiskpartRunner _diskpart;
    private readonly IDialogService _dialogs;

    private DiskViewModel? _selectedDisk;
    private SegmentViewModel? _selectedSegment;
    private bool _isBusy;
    private string _busyText = "";
    private string _log = "";
    private string _status = "";
    private double? _progress;

    // Where the last log line starts, and its progress template if it was a progress line, so repeats replace it.
    private int _lastLogLineStart;
    private string? _lastProgressTemplate;

    public MainViewModel(StorageQueryService storage, DiskpartRunner diskpart, IDialogService dialogs)
    {
        _storage = storage;
        _diskpart = diskpart;
        _dialogs = dialogs;

        IsAdministrator = Elevation.IsAdministrator();
        RefreshCommand = new RelayCommand(RefreshAsync, () => !IsBusy);
        NewPartitionCommand = new RelayCommand(NewPartitionAsync, () => CanRun(DiskOperation.CreatePartition));
        FormatCommand = new RelayCommand(FormatAsync, () => CanRun(DiskOperation.FormatPartition));
        DeleteCommand = new RelayCommand(DeleteAsync, () => CanRun(DiskOperation.DeletePartition));
        CleanCommand = new RelayCommand(CleanAsync, () => CanRun(DiskOperation.CleanDisk));
    }

    public bool IsAdministrator { get; }

    public ObservableCollection<DiskViewModel> Disks { get; } = [];

    public ICommand RefreshCommand { get; }
    public ICommand NewPartitionCommand { get; }
    public ICommand FormatCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand CleanCommand { get; }

    public DiskViewModel? SelectedDisk
    {
        get => _selectedDisk;
        set
        {
            if (SetProperty(ref _selectedDisk, value))
            {
                SelectedSegment = value?.Segments.FirstOrDefault(s => s.IsFreeSpace) ?? value?.Segments.FirstOrDefault();
                OnPropertyChanged(nameof(HasSelectedDisk));
                OnPropertyChanged(nameof(Protections));
            }
        }
    }

    public SegmentViewModel? SelectedSegment
    {
        get => _selectedSegment;
        set
        {
            if (SetProperty(ref _selectedSegment, value))
            {
                OnPropertyChanged(nameof(Protections));
            }
        }
    }

    public bool HasSelectedDisk => SelectedDisk is not null;

    /// <summary>Plain-language reasons why actions are unavailable for the current selection.</summary>
    public IReadOnlyList<string> Protections
    {
        get
        {
            if (SelectedDisk is null)
            {
                return [];
            }

            var ops = new List<DiskOperation> { DiskOperation.CleanDisk };
            if (SelectedSegment?.Partition is not null)
            {
                ops.Add(DiskOperation.FormatPartition);
                ops.Add(DiskOperation.DeletePartition);
            }
            else if (SelectedSegment is not null)
            {
                ops.Add(DiskOperation.CreatePartition);
            }

            return ops
                .Select(op => Verdict(op))
                .Where(v => v is not null)
                .SelectMany(v => v!.BlockingReasons)
                .Distinct()
                .ToList();
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public string BusyText
    {
        get => _busyText;
        private set => SetProperty(ref _busyText, value);
    }

    /// <summary>Percent done reported by diskpart, or null while there is no progress to show.</summary>
    public double? Progress
    {
        get => _progress;
        private set
        {
            if (SetProperty(ref _progress, value))
            {
                OnPropertyChanged(nameof(IsProgressIndeterminate));
                OnPropertyChanged(nameof(ProgressText));
            }
        }
    }

    public bool IsProgressIndeterminate => Progress is null;

    public string ProgressText => Progress is { } p ? $"{p:0}% complete" : "";

    public string Log
    {
        get => _log;
        private set => SetProperty(ref _log, value);
    }

    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public async Task RefreshAsync()
    {
        int? diskNumber = SelectedDisk?.Disk.Number;
        ulong? segmentOffset = SelectedSegment?.Segment.Offset;

        try
        {
            Status = "Reading disks…";
            var disks = await _storage.GetDisksAsync();
            Disks.Clear();
            foreach (var disk in disks)
            {
                Disks.Add(new DiskViewModel(disk));
            }

            SelectedDisk = Disks.FirstOrDefault(d => d.Disk.Number == diskNumber)
                ?? Disks.FirstOrDefault(d => !d.HoldsWindows)
                ?? Disks.FirstOrDefault();
            if (SelectedDisk is not null && segmentOffset is { } offset)
            {
                SelectedSegment = SelectedDisk.Segments.FirstOrDefault(s => s.Segment.Offset == offset) ?? SelectedSegment;
            }

            Status = $"{Disks.Count} disk(s) found · {DateTime.Now:t}";
        }
        catch (Exception ex)
        {
            Status = "Couldn't read disks.";
            _dialogs.ShowError("Couldn't read disks", ex.Message);
        }
    }

    private SafetyVerdict? Verdict(DiskOperation op)
    {
        var disk = SelectedDisk?.Disk;
        if (disk is null)
        {
            return null;
        }

        return op switch
        {
            DiskOperation.CreatePartition when SelectedSegment is { IsFreeSpace: true } => SafetyPolicy.Evaluate(op, disk),
            DiskOperation.FormatPartition or DiskOperation.DeletePartition when SelectedSegment?.Partition is { } p => SafetyPolicy.Evaluate(op, disk, p),
            DiskOperation.CleanDisk => SafetyPolicy.Evaluate(op, disk),
            _ => null,
        };
    }

    private bool CanRun(DiskOperation op) => !IsBusy && IsAdministrator && Verdict(op) is { IsAllowed: true };

    private async Task NewPartitionAsync()
    {
        var disk = SelectedDisk!.Disk;
        var segment = SelectedSegment!.Segment;
        var request = _dialogs.AskCreatePartition(disk, segment.Size, UsedDriveLetters());
        if (request is null)
        {
            return;
        }

        bool isLargestRegion = segment.Size >= disk.LargestFreeExtent;
        ulong? offsetKb = isLargestRegion ? null : segment.Offset / 1024;
        ulong expected = request.SizeMb is { } mb ? mb * ByteSize.MiB : segment.Size;

        await RunAsync(
            DiskOperation.CreatePartition,
            disk,
            partitionNumber: null,
            title: "Create partition",
            summary: $"Create a {ByteSize.Format(expected)} partition on disk {disk.Number} ({disk.FriendlyName}).",
            buildScript: _ => DiskpartScriptBuilder.CreatePartition(disk.Number, request.SizeMb, offsetKb, request.Format, expected));
    }

    private async Task FormatAsync()
    {
        var disk = SelectedDisk!.Disk;
        var partition = SelectedSegment!.Partition!;
        var options = _dialogs.AskFormat(disk, partition, UsedDriveLetters(except: partition.DriveLetter));
        if (options is null)
        {
            return;
        }

        await RunAsync(
            DiskOperation.FormatPartition,
            disk,
            partition.Number,
            title: "Format partition",
            summary: $"Format {Describe(partition)} on disk {disk.Number} ({disk.FriendlyName}) as {FileSystems.DisplayName(options.FileSystem)}.",
            buildScript: fresh => DiskpartScriptBuilder.FormatPartition(disk.Number, partition.Number, options, fresh.Size, fresh.DriveLetter));
    }

    private async Task DeleteAsync()
    {
        var disk = SelectedDisk!.Disk;
        var partition = SelectedSegment!.Partition!;

        await RunAsync(
            DiskOperation.DeletePartition,
            disk,
            partition.Number,
            title: "Delete partition",
            summary: $"Delete {Describe(partition)} ({ByteSize.Format(partition.Size)}) on disk {disk.Number} ({disk.FriendlyName}).",
            buildScript: _ => DiskpartScriptBuilder.DeletePartition(disk.Number, partition.Number));
    }

    private async Task CleanAsync()
    {
        var disk = SelectedDisk!.Disk;
        var request = _dialogs.AskClean(disk, UsedDriveLetters(exceptDisk: disk));
        if (request is null)
        {
            return;
        }

        string how = request.SecureErase ? "Securely erase (overwrite with zeros)" : "Clean";
        await RunAsync(
            DiskOperation.CleanDisk,
            disk,
            partitionNumber: null,
            title: "Clean disk",
            summary: $"{how} disk {disk.Number}: {disk.FriendlyName}, {ByteSize.Format(disk.Size)}, {disk.BusType}.",
            buildScript: _ => DiskpartScriptBuilder.Clean(disk.Number, request.SecureErase, request.ConvertTo, request.CreateAndFormat, disk.Size));
    }

    /// <summary>
    /// The one path every change goes through: re-read the disk, make sure it is still the disk the user picked,
    /// re-check the safety policy on fresh data, confirm, check identity once more, then run diskpart.
    /// </summary>
    private async Task RunAsync(DiskOperation op, DiskInfo selected, int? partitionNumber, string title, string summary, Func<PartitionInfo, string> buildScript)
    {
        IsBusy = true;
        BusyText = "Checking the disk…";
        try
        {
            var fresh = await _storage.GetDiskAsync(selected.Number);
            if (fresh is null || !SafetyPolicy.IsSameDisk(selected.Identity, fresh))
            {
                _dialogs.ShowError(title, "The disk list changed (a drive may have been plugged in or removed). Nothing was changed. Check the list and try again.");
                return;
            }

            var partition = partitionNumber is { } n ? fresh.Partitions.FirstOrDefault(p => p.Number == n) : null;
            if (partitionNumber is not null && partition is null)
            {
                _dialogs.ShowError(title, "That partition no longer exists. Nothing was changed.");
                return;
            }

            var verdict = SafetyPolicy.Evaluate(op, fresh, partition);
            if (!verdict.IsAllowed)
            {
                _dialogs.ShowError(title, string.Join(Environment.NewLine, verdict.BlockingReasons));
                return;
            }

            string script;
            try
            {
                script = buildScript(partition ?? new PartitionInfo { Number = 0, Offset = 0, Size = fresh.Size });
            }
            catch (ScriptValidationException ex)
            {
                _dialogs.ShowError(title, ex.Message);
                return;
            }

            BusyText = "Waiting for confirmation…";
            if (!_dialogs.Confirm(new ConfirmationRequest(title, summary, verdict, script)))
            {
                AppendLog($"Cancelled: {summary}");
                return;
            }

            var lastCheck = await _storage.GetDiskAsync(selected.Number);
            if (lastCheck is null || !SafetyPolicy.IsSameDisk(selected.Identity, lastCheck))
            {
                _dialogs.ShowError(title, "The disk changed while the confirmation was open. Nothing was changed.");
                return;
            }

            BusyText = op == DiskOperation.CleanDisk && script.Contains("clean all")
                ? "Securely erasing… this can take hours on large disks. Don't unplug the drive."
                : "Running diskpart… don't unplug the drive.";
            AppendLog($"> {summary}{Environment.NewLine}{script.TrimEnd()}");

            var result = await _diskpart.RunAsync(script, line =>
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    Application.Current.Dispatcher.InvokeAsync(() => AppendDiskpartLine(line.Trim()));
                }
            });

            if (result.Succeeded)
            {
                AppendLog($"Done: {title}.");
                Status = $"{title} finished · {DateTime.Now:t}";
            }
            else
            {
                AppendLog($"diskpart reported an error (exit code {result.ExitCode}).");
                _dialogs.ShowError(title, "diskpart reported an error. The log at the bottom of the window shows what it said.");
            }
        }
        catch (Exception ex)
        {
            _dialogs.ShowError(title, ex.Message);
        }
        finally
        {
            IsBusy = false;
            BusyText = "";
            Progress = null;
            await RefreshAsync();
        }
    }

    private IReadOnlySet<char> UsedDriveLetters(char? except = null, DiskInfo? exceptDisk = null)
    {
        var used = new HashSet<char>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            used.Add(char.ToUpperInvariant(drive.Name[0]));
        }

        // Letters held by partitions that a clean is about to remove become free.
        if (exceptDisk is not null)
        {
            foreach (var p in exceptDisk.Partitions.Where(p => p.DriveLetter is not null))
            {
                used.Remove(p.DriveLetter!.Value);
            }
        }

        if (except is { } letter)
        {
            used.Remove(char.ToUpperInvariant(letter));
        }

        return used;
    }

    private void AppendLog(string text)
    {
        _lastProgressTemplate = null;
        _lastLogLineStart = Log.Length;
        Log += $"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}";
    }

    /// <summary>Logs a diskpart output line, collapsing repeated progress lines into one line that updates in place.</summary>
    private void AppendDiskpartLine(string line)
    {
        if (!ProgressLine.TryParse(line, out int percent, out string template))
        {
            AppendLog("  " + line);
            return;
        }

        Progress = percent;
        string entry = $"[{DateTime.Now:HH:mm:ss}]   {line}{Environment.NewLine}";
        if (template == _lastProgressTemplate)
        {
            Log = Log[.._lastLogLineStart] + entry;
            return;
        }

        _lastLogLineStart = Log.Length;
        _lastProgressTemplate = template;
        Log += entry;
    }

    private static string Describe(PartitionInfo p) =>
        p.DriveLetter is { } letter ? $"drive {letter}:" : $"partition {p.Number}";
}
