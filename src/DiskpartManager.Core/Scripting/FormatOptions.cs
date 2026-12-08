using DiskpartManager.Core.Models;

namespace DiskpartManager.Core.Scripting;

public enum DriveLetterChoice
{
    /// <summary>Let Windows pick the next free letter.</summary>
    Automatic,

    /// <summary>Use <see cref="FormatOptions.DriveLetter"/>.</summary>
    Specific,

    /// <summary>Do not assign a letter.</summary>
    None,
}

public sealed record FormatOptions
{
    public FileSystemType FileSystem { get; init; } = FileSystemType.Ntfs;
    public string Label { get; init; } = "";
    public bool Quick { get; init; } = true;
    public DriveLetterChoice LetterChoice { get; init; } = DriveLetterChoice.Automatic;
    public char? DriveLetter { get; init; }
}

public static class FileSystems
{
    /// <summary>Windows' built-in formatter refuses FAT32 volumes over 32 GB.</summary>
    public const ulong Fat32MaxFormatSize = 32UL * ByteSize.GiB;

    public static string ToDiskpart(FileSystemType fs) => fs switch
    {
        FileSystemType.Ntfs => "ntfs",
        FileSystemType.ExFat => "exfat",
        FileSystemType.Fat32 => "fat32",
        _ => throw new ArgumentOutOfRangeException(nameof(fs)),
    };

    public static string DisplayName(FileSystemType fs) => fs switch
    {
        FileSystemType.Ntfs => "NTFS",
        FileSystemType.ExFat => "exFAT",
        FileSystemType.Fat32 => "FAT32",
        _ => fs.ToString(),
    };

    public static int MaxLabelLength(FileSystemType fs) => fs switch
    {
        FileSystemType.Ntfs => 32,
        FileSystemType.ExFat => 15,
        FileSystemType.Fat32 => 11,
        _ => 11,
    };
}
