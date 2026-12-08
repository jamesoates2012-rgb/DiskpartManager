using DiskpartManager.Core.Models;

namespace DiskpartManager.Core.Scripting;

/// <summary>
/// Checks every value that ends up inside a diskpart script. Anything that fails here is never written to a script,
/// so a label or letter can't smuggle in an extra diskpart command.
/// </summary>
public static class InputValidation
{
    private const string FatForbiddenLabelChars = "*?/\\|,;:+=<>[]\".";

    /// <summary>Returns null when the label is fine, otherwise a message for the user.</summary>
    public static string? ValidateLabel(string label, FileSystemType fs)
    {
        if (label.Length == 0)
        {
            return null;
        }

        int max = FileSystems.MaxLabelLength(fs);
        if (label.Length > max)
        {
            return $"{FileSystems.DisplayName(fs)} labels can be at most {max} characters.";
        }

        if (label.Any(char.IsControl))
        {
            return "The label can't contain line breaks or other control characters.";
        }

        if (label.Contains('"'))
        {
            return "The label can't contain quotation marks.";
        }

        if (fs is FileSystemType.Fat32 or FileSystemType.ExFat && label.IndexOfAny(FatForbiddenLabelChars.ToCharArray()) >= 0)
        {
            return $"{FileSystems.DisplayName(fs)} labels can't contain any of these characters: {FatForbiddenLabelChars}";
        }

        return null;
    }

    public static string? ValidateDriveLetter(char letter)
    {
        char upper = char.ToUpperInvariant(letter);
        if (upper is < 'A' or > 'Z')
        {
            return "Drive letters must be A to Z.";
        }

        if (upper is 'A' or 'B')
        {
            return "A and B are reserved for floppy drives. Choose another letter.";
        }

        return null;
    }

    public static string? ValidateFormat(FormatOptions options, ulong volumeSize)
    {
        if (!Enum.IsDefined(options.FileSystem))
        {
            return "Unknown file system.";
        }

        if (ValidateLabel(options.Label, options.FileSystem) is { } labelError)
        {
            return labelError;
        }

        if (options.FileSystem == FileSystemType.Fat32 && volumeSize > FileSystems.Fat32MaxFormatSize)
        {
            return "Windows can't format FAT32 volumes larger than 32 GB. Choose exFAT or NTFS instead.";
        }

        if (options.LetterChoice == DriveLetterChoice.Specific)
        {
            if (options.DriveLetter is not { } letter)
            {
                return "Choose a drive letter.";
            }

            return ValidateDriveLetter(letter);
        }

        return null;
    }
}
