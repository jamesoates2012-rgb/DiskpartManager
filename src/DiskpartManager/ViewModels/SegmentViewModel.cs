using DiskpartManager.Core.Models;

namespace DiskpartManager.ViewModels;

public sealed class SegmentViewModel(DiskInfo disk, DiskSegment segment)
{
    public DiskInfo Disk { get; } = disk;
    public DiskSegment Segment { get; } = segment;
    public PartitionInfo? Partition => Segment.Partition;

    public bool IsFreeSpace => Segment.Kind == SegmentKind.FreeSpace;

    /// <summary>Relative width in the disk map. Square-root scaling keeps small partitions visible next to huge ones.</summary>
    public double Weight => Math.Sqrt(Math.Max(1, Segment.Size / ByteSize.MiB));

    public string Title => Partition switch
    {
        null => "Unallocated",
        { DriveLetter: { } letter } p => $"{letter}:  {LabelOrDefault(p)}",
        { } p => LabelOrDefault(p),
    };

    public string SizeText => ByteSize.Format(Segment.Size);

    public string Detail => Partition switch
    {
        null => "Free space you can turn into a new partition",
        { } p => string.Join(" · ", new[]
        {
            p.FileSystem ?? "No file system",
            p.FreeSpace is { } free && p.FileSystem is not null ? $"{ByteSize.Format(free)} free" : null,
            Flags(p),
        }.Where(s => !string.IsNullOrEmpty(s))),
    };

    /// <summary>Colour key for the map: free, windows, protected (EFI/MSR/recovery) or data.</summary>
    public string Kind => Partition switch
    {
        null => "Free",
        { IsBoot: true } or { IsSystem: true } or { HasPageFile: true } => "Windows",
        { Role: not PartitionRole.Basic } => "Protected",
        _ => "Data",
    };

    private static string LabelOrDefault(PartitionInfo p) => p.Role switch
    {
        PartitionRole.Basic => string.IsNullOrWhiteSpace(p.Label) ? $"Partition {p.Number}" : p.Label!,
        var role => PartitionRoles.Describe(role),
    };

    private static string Flags(PartitionInfo p)
    {
        var flags = new List<string>();
        if (p.IsBoot) flags.Add("Windows");
        if (p.IsSystem) flags.Add("Boot files");
        if (p.HasPageFile) flags.Add("Page file");
        if (p.IsActive) flags.Add("Active");
        return string.Join(", ", flags);
    }
}
