using System.Windows.Controls;
using DiskpartManager.Core.Models;
using DiskpartManager.Core.Scripting;

namespace DiskpartManager.Views;

/// <summary>File system, label, drive letter and quick-format choices, shared by the create, format and clean dialogs.</summary>
public partial class FormatOptionsPanel : UserControl
{
    private sealed record LetterItem(string Text, DriveLetterChoice Choice, char? Letter)
    {
        public override string ToString() => Text;
    }

    private sealed record FsItem(FileSystemType Fs)
    {
        public override string ToString() => FileSystems.DisplayName(Fs);
    }

    private ulong _volumeSize;

    public FormatOptionsPanel()
    {
        InitializeComponent();
    }

    public void Initialize(ulong volumeSize, bool removable, IReadOnlySet<char> usedLetters, char? currentLetter)
    {
        _volumeSize = volumeSize;
        FileSystemBox.Items.Clear();
        foreach (var fs in new[] { FileSystemType.Ntfs, FileSystemType.ExFat, FileSystemType.Fat32 })
        {
            FileSystemBox.Items.Add(new FsItem(fs));
        }

        var preferred = removable
            ? (volumeSize <= FileSystems.Fat32MaxFormatSize ? FileSystemType.Fat32 : FileSystemType.ExFat)
            : FileSystemType.Ntfs;
        FileSystemBox.SelectedItem = FileSystemBox.Items.Cast<FsItem>().First(i => i.Fs == preferred);

        LetterBox.Items.Clear();
        LetterBox.Items.Add(currentLetter is { } cur
            ? new LetterItem($"Keep {cur}:", DriveLetterChoice.Automatic, null)
            : new LetterItem("Next available letter", DriveLetterChoice.Automatic, null));
        for (char c = 'D'; c <= 'Z'; c++)
        {
            if (!usedLetters.Contains(c) && c != currentLetter)
            {
                LetterBox.Items.Add(new LetterItem($"{c}:", DriveLetterChoice.Specific, c));
            }
        }

        LetterBox.Items.Add(new LetterItem("Don't assign a letter (hidden from Explorer)", DriveLetterChoice.None, null));
        LetterBox.SelectedIndex = 0;
    }

    /// <summary>Volume size used for the FAT32 limit; the create dialog updates it as the size changes.</summary>
    public void SetVolumeSize(ulong bytes)
    {
        _volumeSize = bytes;
        Validate();
    }

    public FormatOptions Options
    {
        get
        {
            var letter = (LetterItem)LetterBox.SelectedItem;
            return new FormatOptions
            {
                FileSystem = ((FsItem)FileSystemBox.SelectedItem).Fs,
                Label = LabelBox.Text.Trim(),
                Quick = QuickBox.IsChecked == true,
                LetterChoice = letter.Choice,
                DriveLetter = letter.Letter,
            };
        }
    }

    /// <summary>Shows and returns the first problem with the current choices, or null when they are fine.</summary>
    public string? Validate()
    {
        if (FileSystemBox?.SelectedItem is null || LetterBox?.SelectedItem is null)
        {
            return null;
        }

        string? error = InputValidation.ValidateFormat(Options, _volumeSize);
        ErrorText.Text = error ?? "";
        return error;
    }

    private void FileSystemBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (FileSystemBox.SelectedItem is not FsItem item)
        {
            return;
        }

        FileSystemHint.Text = item.Fs switch
        {
            FileSystemType.Ntfs => "Best for internal drives used only with Windows.",
            FileSystemType.ExFat => "Best for USB drives and memory cards shared with Macs, cameras or TVs. No 4 GB file limit.",
            FileSystemType.Fat32 => "Works almost everywhere, but files can't be larger than 4 GB and Windows can only format up to 32 GB.",
            _ => "",
        };
        LabelBox.MaxLength = FileSystems.MaxLabelLength(item.Fs);
        Validate();
    }

    private void LabelBox_TextChanged(object sender, TextChangedEventArgs e) => Validate();
}
