using System.Management;
using DiskpartManager.Core.Models;

namespace DiskpartManager.Services;

/// <summary>
/// Reads disks, partitions and volumes from the Windows Storage Management API (WMI, root\Microsoft\Windows\Storage).
/// This is read-only and locale-independent, unlike parsing diskpart's "list disk" text. All changes go through diskpart.
/// </summary>
public sealed class StorageQueryService
{
    private const string StorageScope = @"\\.\root\Microsoft\Windows\Storage";

    public Task<IReadOnlyList<DiskInfo>> GetDisksAsync() => Task.Run(GetDisks);

    public async Task<DiskInfo?> GetDiskAsync(int number) =>
        (await GetDisksAsync()).FirstOrDefault(d => d.Number == number);

    private static IReadOnlyList<DiskInfo> GetDisks()
    {
        var scope = new ManagementScope(StorageScope);
        scope.Connect();

        var pageFileLetters = GetPageFileLetters();
        var volumes = Query(scope, "SELECT Path, DriveLetter, FileSystem, FileSystemLabel, SizeRemaining FROM MSFT_Volume")
            .Select(v => new
            {
                Path = (v["Path"] as string ?? "").ToLowerInvariant(),
                FileSystem = v["FileSystem"] as string,
                Label = v["FileSystemLabel"] as string,
                Free = ToUInt64(v["SizeRemaining"]),
            })
            .Where(v => v.Path.Length > 0)
            .ToDictionary(v => v.Path);

        var partitionsByDisk = Query(scope, "SELECT * FROM MSFT_Partition")
            .Select(p =>
            {
                char? letter = ToDriveLetter(p["DriveLetter"]);
                var accessPaths = (p["AccessPaths"] as string[]) ?? [];
                var volume = accessPaths
                    .Select(a => a.ToLowerInvariant())
                    .Where(volumes.ContainsKey)
                    .Select(a => volumes[a])
                    .FirstOrDefault();

                return (Disk: (int)ToUInt64(p["DiskNumber"]), Partition: new PartitionInfo
                {
                    Number = (int)ToUInt64(p["PartitionNumber"]),
                    Offset = ToUInt64(p["Offset"]),
                    Size = ToUInt64(p["Size"]),
                    DriveLetter = letter,
                    FileSystem = string.IsNullOrEmpty(volume?.FileSystem) ? null : volume!.FileSystem,
                    Label = volume?.Label,
                    FreeSpace = volume?.Free,
                    IsSystem = ToBool(p["IsSystem"]),
                    IsBoot = ToBool(p["IsBoot"]),
                    IsHidden = ToBool(p["IsHidden"]),
                    IsActive = ToBool(p["IsActive"]),
                    HasPageFile = letter is { } l && pageFileLetters.Contains(l),
                    GptType = p["GptType"] as string is { Length: > 0 } g ? g : null,
                    MbrType = p["MbrType"] is null ? null : (int)ToUInt64(p["MbrType"]),
                });
            })
            .GroupBy(x => x.Disk)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Partition).OrderBy(x => x.Offset).ToList());

        return Query(scope, "SELECT * FROM MSFT_Disk")
            .Select(d =>
            {
                int number = (int)ToUInt64(d["Number"]);
                return new DiskInfo
                {
                    Number = number,
                    FriendlyName = (d["FriendlyName"] as string)?.Trim() is { Length: > 0 } n ? n : (d["Model"] as string ?? "Disk").Trim(),
                    SerialNumber = (d["SerialNumber"] as string ?? "").Trim(),
                    UniqueId = d["UniqueId"] as string ?? (d["ObjectId"] as string ?? ""),
                    Size = ToUInt64(d["Size"]),
                    Style = (PartitionStyle)ToUInt64(d["PartitionStyle"]) is var s && Enum.IsDefined(s) ? s : PartitionStyle.Raw,
                    BusType = DescribeBus(ToUInt64(d["BusType"])),
                    IsSystem = ToBool(d["IsSystem"]),
                    IsBoot = ToBool(d["IsBoot"]),
                    IsOffline = ToBool(d["IsOffline"]),
                    IsReadOnly = ToBool(d["IsReadOnly"]),
                    LargestFreeExtent = ToUInt64(d["LargestFreeExtent"]),
                    Partitions = partitionsByDisk.TryGetValue(number, out var parts) ? parts : [],
                };
            })
            .OrderBy(d => d.Number)
            .ToList();
    }

    private static HashSet<char> GetPageFileLetters()
    {
        var letters = new HashSet<char>();
        try
        {
            using var searcher = new ManagementObjectSearcher(@"root\cimv2", "SELECT Name FROM Win32_PageFileUsage");
            foreach (var item in searcher.Get().Cast<ManagementBaseObject>())
            {
                if (item["Name"] is string { Length: > 1 } name && name[1] == ':')
                {
                    letters.Add(char.ToUpperInvariant(name[0]));
                }
            }
        }
        catch (ManagementException)
        {
            // No page file information: the IsBoot/IsSystem flags still protect the Windows disk.
        }

        return letters;
    }

    private static List<ManagementBaseObject> Query(ManagementScope scope, string wql)
    {
        using var searcher = new ManagementObjectSearcher(scope, new ObjectQuery(wql));
        return searcher.Get().Cast<ManagementBaseObject>().ToList();
    }

    private static ulong ToUInt64(object? value) => value is null ? 0 : Convert.ToUInt64(value);

    private static bool ToBool(object? value) => value is bool b && b;

    private static char? ToDriveLetter(object? value)
    {
        char c = value switch
        {
            char ch => ch,
            ushort u => (char)u,
            string { Length: > 0 } s => s[0],
            _ => '\0',
        };
        return char.IsAsciiLetter(c) ? char.ToUpperInvariant(c) : null;
    }

    private static string DescribeBus(ulong busType) => busType switch
    {
        1 => "SCSI",
        3 => "ATA",
        6 => "Fibre Channel",
        7 => "USB",
        8 => "RAID",
        9 => "iSCSI",
        10 => "SAS",
        11 => "SATA",
        12 => "SD",
        13 => "MMC",
        14 => "Virtual",
        15 => "Virtual",
        16 => "Storage Spaces",
        17 => "NVMe",
        _ => "Unknown",
    };
}
