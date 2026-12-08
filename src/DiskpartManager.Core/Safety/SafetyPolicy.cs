using DiskpartManager.Core.Models;

namespace DiskpartManager.Core.Safety;

public enum DiskOperation
{
    CreatePartition,
    FormatPartition,
    DeletePartition,
    CleanDisk,
}

public enum ConfirmationLevel
{
    /// <summary>A plain "are you sure" is enough (nothing is erased).</summary>
    Simple,

    /// <summary>The user must type a phrase that names the target.</summary>
    TypedPhrase,

    /// <summary>Typed phrase plus an explicit acknowledgement that the disk holds Windows.</summary>
    TypedPhraseAndWindowsAcknowledgement,
}

public sealed record SafetyVerdict
{
    public required DiskOperation Operation { get; init; }
    public IReadOnlyList<string> BlockingReasons { get; init; } = [];
    public IReadOnlyList<string> Warnings { get; init; } = [];
    public ConfirmationLevel Confirmation { get; init; }

    /// <summary>The exact text the user must type, when <see cref="Confirmation"/> asks for one.</summary>
    public string ConfirmationPhrase { get; init; } = "";

    public bool IsAllowed => BlockingReasons.Count == 0;
}

/// <summary>
/// Decides whether an operation may run on a disk or partition, what to warn about, and how hard the user must
/// confirm. The UI never builds a destructive script without asking this first, and asks again just before running.
/// </summary>
public static class SafetyPolicy
{
    public static SafetyVerdict Evaluate(DiskOperation operation, DiskInfo disk, PartitionInfo? partition = null)
    {
        var blocks = new List<string>();
        var warnings = new List<string>();

        if (operation is DiskOperation.FormatPartition or DiskOperation.DeletePartition && partition is null)
        {
            throw new ArgumentNullException(nameof(partition), "Format and delete need a partition.");
        }

        if (disk.IsOffline)
        {
            blocks.Add("This disk is offline. Bring it online in Windows before changing it.");
        }

        if (disk.IsReadOnly)
        {
            blocks.Add("This disk is read-only (it may have a write-protect switch).");
        }

        switch (operation)
        {
            case DiskOperation.CleanDisk:
                if (disk.HoldsWindows)
                {
                    blocks.Add("This disk holds the running copy of Windows, its boot files or its page file. Cleaning it would make this PC unbootable, so it is never allowed here.");
                }

                warnings.Add($"Every partition and every file on disk {disk.Number} will be erased.");
                foreach (var p in disk.Partitions.Where(p => p.DriveLetter is not null))
                {
                    warnings.Add($"Drive {p.DriveLetter}: ({DescribeVolume(p)}) will disappear.");
                }

                break;

            case DiskOperation.FormatPartition:
            case DiskOperation.DeletePartition:
                AddPartitionBlocks(operation, partition!, blocks);
                warnings.Add(operation == DiskOperation.FormatPartition
                    ? $"All files on {DescribeTarget(partition!)} will be erased."
                    : $"{DescribeTarget(partition!)} and all of its files will be removed.");
                if (disk.HoldsWindows)
                {
                    warnings.Add("This disk also holds Windows. Double-check that you picked the right partition.");
                }

                break;

            case DiskOperation.CreatePartition:
                if (disk.Style == PartitionStyle.Raw)
                {
                    blocks.Add("This disk isn't initialized yet. Use Clean disk and choose GPT or MBR first.");
                }

                if (disk.HoldsWindows)
                {
                    warnings.Add("This disk holds Windows. Creating a partition in free space doesn't touch existing data.");
                }

                break;
        }

        var level = operation switch
        {
            DiskOperation.CreatePartition => ConfirmationLevel.Simple,
            _ when disk.HoldsWindows => ConfirmationLevel.TypedPhraseAndWindowsAcknowledgement,
            _ => ConfirmationLevel.TypedPhrase,
        };

        return new SafetyVerdict
        {
            Operation = operation,
            BlockingReasons = blocks,
            Warnings = warnings,
            Confirmation = level,
            ConfirmationPhrase = level == ConfirmationLevel.Simple ? "" : PhraseFor(operation, disk, partition),
        };
    }

    /// <summary>
    /// True when the disk the user picked is still the disk at that number. Disk numbers can change when drives are
    /// plugged in or removed, so this runs right before diskpart starts.
    /// </summary>
    public static bool IsSameDisk(DiskIdentity selected, DiskInfo current) =>
        selected.Number == current.Number
        && selected.Size == current.Size
        && string.Equals(selected.UniqueId, current.UniqueId, StringComparison.OrdinalIgnoreCase);

    public static string PhraseFor(DiskOperation operation, DiskInfo disk, PartitionInfo? partition) => operation switch
    {
        DiskOperation.CleanDisk => $"CLEAN DISK {disk.Number}",
        DiskOperation.FormatPartition when partition!.DriveLetter is { } letter => $"FORMAT {char.ToUpperInvariant(letter)}",
        DiskOperation.FormatPartition => $"FORMAT PARTITION {partition!.Number}",
        DiskOperation.DeletePartition => $"DELETE PARTITION {partition!.Number}",
        _ => "",
    };

    /// <summary>Typed confirmations ignore case and surrounding spaces, but nothing else.</summary>
    public static bool PhraseMatches(string expected, string typed) =>
        expected.Length > 0 && string.Equals(expected.Trim(), typed.Trim(), StringComparison.OrdinalIgnoreCase);

    private static void AddPartitionBlocks(DiskOperation operation, PartitionInfo partition, List<string> blocks)
    {
        string verb = operation == DiskOperation.FormatPartition ? "formatted" : "deleted";

        if (partition.IsBoot)
        {
            blocks.Add($"This is the partition Windows is running from. It can't be {verb}.");
        }

        if (partition.IsSystem)
        {
            blocks.Add($"This partition holds this PC's boot files. It can't be {verb}.");
        }

        if (partition.HasPageFile)
        {
            blocks.Add($"Windows is using a page file on this partition. It can't be {verb}.");
        }

        switch (partition.Role)
        {
            case PartitionRole.EfiSystem:
                blocks.Add($"EFI system partitions can't be {verb} here. To wipe a whole non-Windows disk, use Clean disk.");
                break;
            case PartitionRole.MicrosoftReserved:
                blocks.Add($"Microsoft reserved partitions can't be {verb} here. To wipe a whole non-Windows disk, use Clean disk.");
                break;
            case PartitionRole.Recovery:
                blocks.Add($"Recovery partitions can't be {verb} here. To wipe a whole non-Windows disk, use Clean disk.");
                break;
        }
    }

    private static string DescribeTarget(PartitionInfo p) =>
        p.DriveLetter is { } letter ? $"drive {char.ToUpperInvariant(letter)}:" : $"partition {p.Number}";

    private static string DescribeVolume(PartitionInfo p)
    {
        string label = string.IsNullOrWhiteSpace(p.Label) ? "no label" : p.Label!;
        return $"{label}, {ByteSize.Format(p.Size)}";
    }
}
