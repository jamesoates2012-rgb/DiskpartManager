using DiskpartManager.Core.Output;

namespace DiskpartManager.Core.Tests;

public class ProgressLineTests
{
    [Theory]
    [InlineData("  0 percent completed", 0)]
    [InlineData("100 percent completed", 100)]
    [InlineData(" 42 Prozent bearbeitet", 42)]
    [InlineData("57 % terminé", 57)]
    public void Recognises_progress_lines(string line, int expected)
    {
        Assert.True(ProgressLine.TryParse(line, out int percent, out _));
        Assert.Equal(expected, percent);
    }

    [Theory]
    [InlineData("DiskPart successfully formatted the volume.")]
    [InlineData("Disk 1 is now the selected disk.")]
    [InlineData("250 percent completed")]
    [InlineData("")]
    public void Ignores_other_lines(string line)
    {
        Assert.False(ProgressLine.TryParse(line, out _, out _));
    }

    [Fact]
    public void Same_message_with_different_numbers_has_the_same_template()
    {
        ProgressLine.TryParse("0 percent completed", out _, out var a);
        ProgressLine.TryParse("100 percent completed", out _, out var b);

        Assert.Equal(a, b);
    }
}
