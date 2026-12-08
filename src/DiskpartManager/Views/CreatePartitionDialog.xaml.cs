using System.Globalization;
using System.Windows;
using DiskpartManager.Core.Models;
using DiskpartManager.Services;

namespace DiskpartManager.Views;

public partial class CreatePartitionDialog : Window
{
    private readonly ulong _freeBytes;
    private bool _ready;

    public CreatePartitionDialog(DiskInfo disk, ulong freeBytes, IReadOnlySet<char> usedLetters)
    {
        InitializeComponent();
        _freeBytes = freeBytes;
        Heading.Text = $"New partition on disk {disk.Number} ({ByteSize.Format(freeBytes)} free)";
        SizeBox.Text = (freeBytes / ByteSize.GiB).ToString(CultureInfo.CurrentCulture);
        OptionsPanel.Initialize(freeBytes, disk.IsRemovableBus, usedLetters, null);
        _ready = true;
    }

    public CreatePartitionRequest? Result { get; private set; }

    /// <summary>Requested size in MB (null = all free space) and an error message when the input is invalid.</summary>
    private (ulong? SizeMb, string? Error) ReadSize()
    {
        if (UseAllRadio.IsChecked == true)
        {
            return (null, null);
        }

        if (!double.TryParse(SizeBox.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double value) || value <= 0)
        {
            return (null, "Enter a size greater than zero.");
        }

        double mb = UnitBox.SelectedIndex == 0 ? value * 1024 : value;
        ulong maxMb = _freeBytes / ByteSize.MiB;
        if (mb > maxMb)
        {
            return (null, $"There's only {ByteSize.Format(_freeBytes)} free.");
        }

        return mb < 1 ? (null, "The partition must be at least 1 MB.") : ((ulong)Math.Floor(mb), null);
    }

    private void Size_Changed(object sender, RoutedEventArgs e)
    {
        if (!_ready)
        {
            return;
        }

        var (sizeMb, error) = ReadSize();
        SizeError.Text = error ?? "";
        OptionsPanel.SetVolumeSize(sizeMb is { } mb ? mb * ByteSize.MiB : _freeBytes);
    }

    private void Format_Changed(object sender, RoutedEventArgs e)
    {
        if (_ready)
        {
            OptionsPanel.Visibility = FormatBox.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        var (sizeMb, error) = ReadSize();
        SizeError.Text = error ?? "";
        bool format = FormatBox.IsChecked == true;
        if (error is not null || (format && OptionsPanel.Validate() is not null))
        {
            return;
        }

        Result = new CreatePartitionRequest(sizeMb, format ? OptionsPanel.Options : null);
        DialogResult = true;
    }
}
