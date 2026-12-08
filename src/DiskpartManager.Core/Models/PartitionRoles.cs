namespace DiskpartManager.Core.Models;

public enum PartitionRole
{
    Basic,
    EfiSystem,
    MicrosoftReserved,
    Recovery,
    Other,
}

public static class PartitionRoles
{
    public const string EfiSystemGuid = "{c12a7328-f81f-11d2-ba4b-00a0c93ec93b}";
    public const string MicrosoftReservedGuid = "{e3c9e316-0b5c-4db8-817d-f92df00215ae}";
    public const string BasicDataGuid = "{ebd0a0a2-b9e5-4433-87c0-68b6b72699c7}";
    public const string RecoveryGuid = "{de94bba4-06d1-4d40-a16a-bfd50179d6ac}";

    public static PartitionRole Classify(PartitionInfo partition)
    {
        if (partition.GptType is { } gpt)
        {
            return gpt.Trim().ToLowerInvariant() switch
            {
                EfiSystemGuid => PartitionRole.EfiSystem,
                MicrosoftReservedGuid => PartitionRole.MicrosoftReserved,
                RecoveryGuid => PartitionRole.Recovery,
                BasicDataGuid => PartitionRole.Basic,
                _ => PartitionRole.Other,
            };
        }

        return partition.MbrType switch
        {
            0x27 => PartitionRole.Recovery,
            0xEF => PartitionRole.EfiSystem,
            _ => PartitionRole.Basic,
        };
    }

    public static string Describe(PartitionRole role) => role switch
    {
        PartitionRole.EfiSystem => "EFI system partition",
        PartitionRole.MicrosoftReserved => "Microsoft reserved partition",
        PartitionRole.Recovery => "Recovery partition",
        PartitionRole.Other => "Other partition type",
        _ => "Data partition",
    };
}
