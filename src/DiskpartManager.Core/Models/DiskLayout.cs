namespace DiskpartManager.Core.Models;

public enum SegmentKind
{
    Partition,
    FreeSpace,
}

/// <summary>One slice of the disk map: a partition or a run of unallocated space.</summary>
public sealed record DiskSegment(SegmentKind Kind, ulong Offset, ulong Size, PartitionInfo? Partition);

public static class DiskLayout
{
    /// <summary>Gaps smaller than this (alignment padding, GPT headers) are not shown as usable free space.</summary>
    public const ulong MinimumFreeSegment = 16UL * 1024 * 1024;

    public static IReadOnlyList<DiskSegment> GetSegments(DiskInfo disk)
    {
        var segments = new List<DiskSegment>();
        ulong cursor = 0;

        foreach (var partition in disk.Partitions.OrderBy(p => p.Offset))
        {
            if (partition.Offset > cursor && partition.Offset - cursor >= MinimumFreeSegment)
            {
                segments.Add(new DiskSegment(SegmentKind.FreeSpace, cursor, partition.Offset - cursor, null));
            }

            segments.Add(new DiskSegment(SegmentKind.Partition, partition.Offset, partition.Size, partition));
            cursor = Math.Max(cursor, partition.Offset + partition.Size);
        }

        if (disk.Size > cursor && disk.Size - cursor >= MinimumFreeSegment)
        {
            segments.Add(new DiskSegment(SegmentKind.FreeSpace, cursor, disk.Size - cursor, null));
        }

        return segments;
    }
}
