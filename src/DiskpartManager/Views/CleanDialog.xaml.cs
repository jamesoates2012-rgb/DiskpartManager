using System.Windows;
using DiskpartManager.Core.Models;
using DiskpartManager.Services;

namespace DiskpartManager.Views;

public partial class CleanDialog : Window
{
    private const ulong MbrMaxSize = 2UL * 1024 * ByteSize.GiB;
    private readonly DiskInfo _disk;
    private bool _ready;

    public CleanDialog(DiskInfo disk, IReadOnlySet<char> usedLetters)
    {
        InitializeComponent();
        _disk = disk;
        Heading.Text = $"Clean disk {disk.Number}: {disk.FriendlyName} ({ByteSize.Format(disk.Size)}, {disk.BusType})";

        var letters = disk.Partitions.Where(p => p.DriveLetter is not null).Select(p => $"{p.DriveLetter}:").ToList();
        WarningText.Text = letters.Count > 0
            ? $"Everything on this disk will be erased, including drive(s) {string.Join(", ", letters)}. Make sure you have a backup."
            : "Everything on this disk will be erased. Make sure you have a backup.";

        StyleBox.SelectedIndex = disk.IsRemovableBus && disk.Size <= MbrMaxSize ? 1 : 0;
        OptionsPanel.Initialize(disk.Size, disk.IsRemovableBus, usedLetters, null);
        _ready = true;
        Style_Changed(this, new RoutedEventArgs());
    }

    public CleanRequest? Result { get; private set; }

    private PartitionStyle SelectedStyle => StyleBox.SelectedIndex == 1 ? PartitionStyle.Mbr : PartitionStyle.Gpt;

    private string? StyleProblem() =>
        SelectedStyle == PartitionStyle.Mbr && _disk.Size > MbrMaxSize
            ? "MBR can only use the first 2 TB of a disk. Choose GPT for this disk."
            : null;

    private void Prepare_Changed(object sender, RoutedEventArgs e)
    {
        if (_ready)
        {
            PreparePanel.Visibility = PrepareBox.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void Style_Changed(object sender, RoutedEventArgs e)
    {
        if (_ready)
        {
            StyleError.Text = StyleProblem() ?? "";
        }
    }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        bool prepare = PrepareBox.IsChecked == true;
        if (prepare && (StyleProblem() is not null || OptionsPanel.Validate() is not null))
        {
            return;
        }

        Result = new CleanRequest(
            SecureErase: SecureRadio.IsChecked == true,
            ConvertTo: prepare ? SelectedStyle : null,
            CreateAndFormat: prepare ? OptionsPanel.Options : null);
        DialogResult = true;
    }
}
