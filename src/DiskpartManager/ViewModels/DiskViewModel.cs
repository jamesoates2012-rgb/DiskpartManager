using DiskpartManager.Core.Models;

namespace DiskpartManager.ViewModels;

public sealed class DiskViewModel(DiskInfo disk)
{
    public DiskInfo Disk { get; } = disk;

    public string Title => $"Disk {Disk.Number}";
    public string Name => Disk.FriendlyName;
    public string Summary => $"{ByteSize.Format(Disk.Size)} · {Disk.BusType} · {StyleText}";

    public string StyleText => Disk.Style switch
    {
        PartitionStyle.Gpt => "GPT",
        PartitionStyle.Mbr => "MBR",
        _ => "Not initialized",
    };

    public bool HoldsWindows => Disk.HoldsWindows;
    public bool IsRemovable => Disk.IsRemovableBus;
    public bool IsOffline => Disk.IsOffline;
    public bool IsReadOnly => Disk.IsReadOnly;

    public string Icon => Disk.IsRemovableBus ? "" : ""; // USB / hard drive glyphs (Segoe MDL2 Assets)

    public IReadOnlyList<SegmentViewModel> Segments { get; } =
        DiskLayout.GetSegments(disk).Select(s => new SegmentViewModel(disk, s)).ToList();
}
