using DiskpartManager.Core.Models;
using DiskpartManager.Core.Scripting;

namespace DiskpartManager.Core.Tests;

public class ScriptBuilderTests
{
    private static string[] Lines(string script) => script.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void Clean_selects_disk_first()
    {
        Assert.Equal(new[] {"select disk 3", "clean"}, Lines(DiskpartScriptBuilder.Clean(3, false, null, null, ByteSize.GiB)));
    }

    [Fact]
    public void Clean_and_prepare_creates_formats_and_assigns()
    {
        var format = new FormatOptions { FileSystem = FileSystemType.ExFat, Label = "BACKUP" };

        var lines = Lines(DiskpartScriptBuilder.Clean(2, true, PartitionStyle.Gpt, format, 64 * ByteSize.GiB));

        Assert.Equal(new[] {"select disk 2", "clean all", "convert gpt", "create partition primary", "format fs=exfat label=\"BACKUP\" quick", "assign"}, lines);
    }

    [Fact]
    public void Create_partition_with_size_and_specific_letter()
    {
        var format = new FormatOptions { LetterChoice = DriveLetterChoice.Specific, DriveLetter = 'x' };

        var lines = Lines(DiskpartScriptBuilder.CreatePartition(1, 2048, null, format, 2 * ByteSize.GiB));

        Assert.Equal(new[] {"select disk 1", "create partition primary size=2048", "format fs=ntfs quick", "assign letter=X"}, lines);
    }

    [Fact]
    public void Format_existing_partition_keeps_its_letter_by_default()
    {
        var lines = Lines(DiskpartScriptBuilder.FormatPartition(1, 2, new FormatOptions(), ByteSize.GiB, 'E'));

        Assert.Equal(new[] {"select disk 1", "select partition 2", "format fs=ntfs quick"}, lines);
    }

    [Fact]
    public void Format_existing_partition_can_change_its_letter()
    {
        var options = new FormatOptions { LetterChoice = DriveLetterChoice.Specific, DriveLetter = 'G' };

        var lines = Lines(DiskpartScriptBuilder.FormatPartition(1, 2, options, ByteSize.GiB, 'E'));

        Assert.Equal(new[] {"select disk 1", "select partition 2", "format fs=ntfs quick", "remove letter=E", "assign letter=G"}, lines);
    }

    [Fact]
    public void Delete_never_uses_override()
    {
        var script = DiskpartScriptBuilder.DeletePartition(1, 2);

        Assert.DoesNotContain("override", script);
        Assert.EndsWith("delete partition\r\n", script);
    }

    [Theory]
    [InlineData("bad\"label")]
    [InlineData("two\r\nclean")]
    public void Labels_that_could_inject_commands_are_rejected(string label)
    {
        var options = new FormatOptions { Label = label };

        Assert.Throws<ScriptValidationException>(() => DiskpartScriptBuilder.FormatPartition(1, 1, options, ByteSize.GiB, null));
    }

    [Fact]
    public void Fat32_over_32GB_is_rejected()
    {
        var options = new FormatOptions { FileSystem = FileSystemType.Fat32 };

        Assert.Throws<ScriptValidationException>(() => DiskpartScriptBuilder.FormatPartition(1, 1, options, 64 * ByteSize.GiB, null));
    }

    [Fact]
    public void Fat32_label_length_is_enforced()
    {
        Assert.NotNull(InputValidation.ValidateLabel("TWELVECHARSX", FileSystemType.Fat32));
        Assert.Null(InputValidation.ValidateLabel("ELEVENCHARS", FileSystemType.Fat32));
    }

    [Fact]
    public void Creating_a_partition_on_a_cleaned_disk_requires_a_partition_style()
    {
        Assert.Throws<ScriptValidationException>(() => DiskpartScriptBuilder.Clean(2, false, null, new FormatOptions(), ByteSize.GiB));
    }
}
