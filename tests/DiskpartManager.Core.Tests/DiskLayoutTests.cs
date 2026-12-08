using DiskpartManager.Core.Models;

namespace DiskpartManager.Core.Tests;

public class DiskLayoutTests
{
    [Fact]
    public void Shows_free_space_between_and_after_partitions_but_hides_alignment_gaps()
    {
        var disk = TestDisks.UsbStick(
            TestDisks.Data(1, ByteSize.MiB, 10 * ByteSize.GiB),
            TestDisks.Data(2, 20 * ByteSize.GiB, 10 * ByteSize.GiB, 'F'));

        var segments = DiskLayout.GetSegments(disk);

        Assert.Equal(new[] {SegmentKind.Partition, SegmentKind.FreeSpace, SegmentKind.Partition, SegmentKind.FreeSpace},
            segments.Select(s => s.Kind));
        Assert.Equal(34 * ByteSize.GiB, segments[^1].Size);
    }

    [Fact]
    public void Empty_disk_is_one_free_segment()
    {
        var segments = DiskLayout.GetSegments(TestDisks.UsbStick());

        Assert.Single(segments);
        Assert.Equal(SegmentKind.FreeSpace, segments[0].Kind);
    }
}
