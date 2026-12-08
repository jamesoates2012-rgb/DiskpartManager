using DiskpartManager.Core.Models;

namespace DiskpartManager.Core.Tests;

internal static class TestDisks
{
    public static PartitionInfo Data(int number, ulong offset, ulong size, char? letter = 'E') => new()
    {
        Number = number,
        Offset = offset,
        Size = size,
        DriveLetter = letter,
        FileSystem = "NTFS",
        Label = "Data",
        GptType = PartitionRoles.BasicDataGuid,
    };

    public static DiskInfo UsbStick(params PartitionInfo[] partitions) => new()
    {
        Number = 2,
        FriendlyName = "SanDisk Ultra",
        UniqueId = "USB-1234",
        Size = 64 * ByteSize.GiB,
        Style = PartitionStyle.Gpt,
        BusType = "USB",
        Partitions = partitions,
    };

    public static DiskInfo WindowsDisk()
    {
        var efi = new PartitionInfo { Number = 1, Offset = ByteSize.MiB, Size = 100 * ByteSize.MiB, IsSystem = true, GptType = PartitionRoles.EfiSystemGuid };
        var msr = new PartitionInfo { Number = 2, Offset = 101 * ByteSize.MiB, Size = 16 * ByteSize.MiB, GptType = PartitionRoles.MicrosoftReservedGuid };
        var c = new PartitionInfo { Number = 3, Offset = 117 * ByteSize.MiB, Size = 400 * ByteSize.GiB, DriveLetter = 'C', IsBoot = true, HasPageFile = true, GptType = PartitionRoles.BasicDataGuid };
        var d = Data(4, 117 * ByteSize.MiB + 400 * ByteSize.GiB, 50 * ByteSize.GiB, 'D');
        return new DiskInfo
        {
            Number = 0,
            FriendlyName = "Samsung SSD 990",
            UniqueId = "NVME-0",
            Size = 512 * ByteSize.GiB,
            Style = PartitionStyle.Gpt,
            BusType = "NVMe",
            IsSystem = true,
            IsBoot = true,
            Partitions = [efi, msr, c, d],
        };
    }
}
