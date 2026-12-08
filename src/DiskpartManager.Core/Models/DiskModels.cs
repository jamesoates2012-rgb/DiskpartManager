namespace DiskpartManager.Core.Models;

public enum PartitionStyle
{
    Raw = 0,
    Mbr = 1,
    Gpt = 2,
}

public enum FileSystemType
{
    Ntfs,
    ExFat,
    Fat32,
}

/// <summary>A physical or virtual disk as Windows' storage stack reports it.</summary>
public sealed record DiskInfo
{
    public required int Number { get; init; }
    public required string FriendlyName { get; init; }
    public string SerialNumber { get; init; } = "";

    /// <summary>Stable identifier used to make sure the disk did not change between selection and execution.</summary>
    public string UniqueId { get; init; } = "";

    public required ulong Size { get; init; }
    public PartitionStyle Style { get; init; }
    public string BusType { get; init; } = "Unknown";

    /// <summary>The disk holds the system (EFI / active) partition.</summary>
    public bool IsSystem { get; init; }

    /// <summary>The disk holds the running Windows installation.</summary>
    public bool IsBoot { get; init; }

    public bool IsOffline { get; init; }
    public bool IsReadOnly { get; init; }
    public ulong LargestFreeExtent { get; init; }
    public IReadOnlyList<PartitionInfo> Partitions { get; init; } = [];

    /// <summary>True when the disk holds Windows itself, its boot files, or an active page file.</summary>
    public bool HoldsWindows => IsSystem || IsBoot || Partitions.Any(p => p.IsSystem || p.IsBoot || p.HasPageFile);

    public bool IsRemovableBus => BusType is "USB" or "SD" or "MMC";

    public DiskIdentity Identity => new(Number, UniqueId, Size);
}

public sealed record PartitionInfo
{
    public required int Number { get; init; }
    public required ulong Offset { get; init; }
    public required ulong Size { get; init; }
    public char? DriveLetter { get; init; }
    public string? FileSystem { get; init; }
    public string? Label { get; init; }
    public ulong? FreeSpace { get; init; }
    public bool IsSystem { get; init; }
    public bool IsBoot { get; init; }
    public bool IsHidden { get; init; }
    public bool IsActive { get; init; }
    public bool HasPageFile { get; init; }

    /// <summary>GPT partition type GUID in braces, e.g. {ebd0a0a2-...}; null on MBR disks.</summary>
    public string? GptType { get; init; }

    /// <summary>MBR partition type byte; null on GPT disks.</summary>
    public int? MbrType { get; init; }

    public PartitionRole Role => PartitionRoles.Classify(this);
}

/// <summary>Enough to tell whether "disk N" still means the same physical disk.</summary>
public sealed record DiskIdentity(int Number, string UniqueId, ulong Size);
