using System.Globalization;
using System.Text;
using DiskpartManager.Core.Models;

namespace DiskpartManager.Core.Scripting;

public sealed class ScriptValidationException(string message) : Exception(message);

/// <summary>
/// Builds diskpart scripts (run with <c>diskpart /s</c>). Every script selects its disk by number explicitly, and
/// every value is validated first. Diskpart stops at the first failing command when run from a script.
/// </summary>
public static class DiskpartScriptBuilder
{
    public static string Clean(int diskNumber, bool secureErase, PartitionStyle? convertTo, FormatOptions? createAndFormat, ulong diskSize)
    {
        RequireDiskNumber(diskNumber);
        if (createAndFormat is not null && convertTo is null)
        {
            throw new ScriptValidationException("Choose GPT or MBR before creating a partition on a cleaned disk.");
        }

        if (convertTo == PartitionStyle.Raw)
        {
            throw new ScriptValidationException("A disk can only be converted to GPT or MBR.");
        }

        var sb = new StringBuilder();
        Line(sb, $"select disk {diskNumber}");
        Line(sb, secureErase ? "clean all" : "clean");

        if (convertTo is { } style)
        {
            Line(sb, style == PartitionStyle.Gpt ? "convert gpt" : "convert mbr");
        }

        if (createAndFormat is not null)
        {
            Line(sb, "create partition primary");
            AppendFormatAndLetter(sb, createAndFormat, diskSize);
        }

        return sb.ToString();
    }

    /// <param name="sizeMb">Size in MB, or null to use the largest free extent.</param>
    /// <param name="offsetKb">Where to place the partition (KB from the start of the disk), or null to let diskpart choose.</param>
    public static string CreatePartition(int diskNumber, ulong? sizeMb, ulong? offsetKb, FormatOptions? format, ulong expectedSizeBytes)
    {
        RequireDiskNumber(diskNumber);
        if (sizeMb is 0)
        {
            throw new ScriptValidationException("The partition size must be at least 1 MB.");
        }

        var sb = new StringBuilder();
        Line(sb, $"select disk {diskNumber}");
        var create = new StringBuilder("create partition primary");
        if (sizeMb is { } size)
        {
            create.Append(CultureInfo.InvariantCulture, $" size={size}");
        }

        if (offsetKb is { } offset)
        {
            create.Append(CultureInfo.InvariantCulture, $" offset={offset}");
        }

        Line(sb, create.ToString());

        if (format is not null)
        {
            AppendFormatAndLetter(sb, format, expectedSizeBytes);
        }

        return sb.ToString();
    }

    /// <param name="currentLetter">The partition's drive letter today, if it has one.</param>
    public static string FormatPartition(int diskNumber, int partitionNumber, FormatOptions format, ulong partitionSize, char? currentLetter)
    {
        RequireDiskNumber(diskNumber);
        RequirePartitionNumber(partitionNumber);

        var sb = new StringBuilder();
        Line(sb, $"select disk {diskNumber}");
        Line(sb, $"select partition {partitionNumber}");
        AppendFormatAndLetter(sb, format, partitionSize, currentLetter);
        return sb.ToString();
    }

    /// <summary>Deletes a partition. Never uses <c>override</c>, so diskpart's own protection of system partitions stays on.</summary>
    public static string DeletePartition(int diskNumber, int partitionNumber)
    {
        RequireDiskNumber(diskNumber);
        RequirePartitionNumber(partitionNumber);

        var sb = new StringBuilder();
        Line(sb, $"select disk {diskNumber}");
        Line(sb, $"select partition {partitionNumber}");
        Line(sb, "delete partition");
        return sb.ToString();
    }

    private static void AppendFormatAndLetter(StringBuilder sb, FormatOptions format, ulong volumeSize, char? currentLetter = null)
    {
        if (InputValidation.ValidateFormat(format, volumeSize) is { } error)
        {
            throw new ScriptValidationException(error);
        }

        var cmd = new StringBuilder("format fs=");
        cmd.Append(FileSystems.ToDiskpart(format.FileSystem));
        if (format.Label.Length > 0)
        {
            cmd.Append(" label=\"").Append(format.Label).Append('"');
        }

        if (format.Quick)
        {
            cmd.Append(" quick");
        }

        Line(sb, cmd.ToString());

        char? current = currentLetter is { } c ? char.ToUpperInvariant(c) : null;
        switch (format.LetterChoice)
        {
            case DriveLetterChoice.Specific:
                char wanted = char.ToUpperInvariant(format.DriveLetter!.Value);
                if (current == wanted)
                {
                    break;
                }

                if (current is { } old)
                {
                    Line(sb, $"remove letter={old}");
                }

                Line(sb, $"assign letter={wanted}");
                break;
            case DriveLetterChoice.Automatic when current is null:
                Line(sb, "assign");
                break;
            case DriveLetterChoice.None when current is { } existing:
                Line(sb, $"remove letter={existing}");
                break;
        }
    }

    private static void RequireDiskNumber(int diskNumber)
    {
        if (diskNumber < 0)
        {
            throw new ScriptValidationException("Invalid disk number.");
        }
    }

    private static void RequirePartitionNumber(int partitionNumber)
    {
        if (partitionNumber < 1)
        {
            throw new ScriptValidationException("Invalid partition number.");
        }
    }

    private static void Line(StringBuilder sb, string line) => sb.Append(line).Append("\r\n");
}
