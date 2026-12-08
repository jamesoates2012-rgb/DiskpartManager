using System.Windows;
using DiskpartManager.Core.Models;
using DiskpartManager.Core.Scripting;

namespace DiskpartManager.Views;

public partial class FormatDialog : Window
{
    public FormatDialog(DiskInfo disk, PartitionInfo partition, IReadOnlySet<char> usedLetters)
    {
        InitializeComponent();
        string name = partition.DriveLetter is { } l ? $"drive {l}:" : $"partition {partition.Number}";
        Heading.Text = $"Format {name} ({ByteSize.Format(partition.Size)}) on disk {disk.Number}";
        OptionsPanel.Initialize(partition.Size, disk.IsRemovableBus, usedLetters, partition.DriveLetter);
    }

    public FormatOptions? Result { get; private set; }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        if (OptionsPanel.Validate() is not null)
        {
            return;
        }

        Result = OptionsPanel.Options;
        DialogResult = true;
    }
}
