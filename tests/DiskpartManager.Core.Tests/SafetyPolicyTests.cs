using DiskpartManager.Core.Models;
using DiskpartManager.Core.Safety;

namespace DiskpartManager.Core.Tests;

public class SafetyPolicyTests
{
    [Fact]
    public void Cleaning_the_Windows_disk_is_always_blocked()
    {
        var verdict = SafetyPolicy.Evaluate(DiskOperation.CleanDisk, TestDisks.WindowsDisk());

        Assert.False(verdict.IsAllowed);
    }

    [Fact]
    public void Cleaning_a_disk_with_a_page_file_is_blocked_even_if_not_flagged_system()
    {
        var disk = TestDisks.UsbStick(TestDisks.Data(1, ByteSize.MiB, ByteSize.GiB) with { HasPageFile = true });

        Assert.False(SafetyPolicy.Evaluate(DiskOperation.CleanDisk, disk).IsAllowed);
    }

    [Fact]
    public void Cleaning_a_usb_stick_needs_typed_disk_number()
    {
        var verdict = SafetyPolicy.Evaluate(DiskOperation.CleanDisk, TestDisks.UsbStick(TestDisks.Data(1, ByteSize.MiB, ByteSize.GiB)));

        Assert.True(verdict.IsAllowed);
        Assert.Equal(ConfirmationLevel.TypedPhrase, verdict.Confirmation);
        Assert.Equal("CLEAN DISK 2", verdict.ConfirmationPhrase);
        Assert.Contains(verdict.Warnings, w => w.Contains("Drive E:"));
    }

    [Theory]
    [InlineData(1)] // EFI
    [InlineData(2)] // MSR
    [InlineData(3)] // C: (boot + page file)
    public void Protected_partitions_cannot_be_formatted_or_deleted(int partitionNumber)
    {
        var disk = TestDisks.WindowsDisk();
        var partition = disk.Partitions.Single(p => p.Number == partitionNumber);

        Assert.False(SafetyPolicy.Evaluate(DiskOperation.FormatPartition, disk, partition).IsAllowed);
        Assert.False(SafetyPolicy.Evaluate(DiskOperation.DeletePartition, disk, partition).IsAllowed);
    }

    [Fact]
    public void Data_partition_on_windows_disk_needs_extra_acknowledgement()
    {
        var disk = TestDisks.WindowsDisk();
        var d = disk.Partitions.Single(p => p.DriveLetter == 'D');

        var verdict = SafetyPolicy.Evaluate(DiskOperation.FormatPartition, disk, d);

        Assert.True(verdict.IsAllowed);
        Assert.Equal(ConfirmationLevel.TypedPhraseAndWindowsAcknowledgement, verdict.Confirmation);
        Assert.Equal("FORMAT D", verdict.ConfirmationPhrase);
    }

    [Fact]
    public void Offline_and_read_only_disks_are_blocked()
    {
        var disk = TestDisks.UsbStick() with { IsOffline = true, IsReadOnly = true };

        var verdict = SafetyPolicy.Evaluate(DiskOperation.CleanDisk, disk);

        Assert.Equal(2, verdict.BlockingReasons.Count);
    }

    [Fact]
    public void Creating_a_partition_needs_an_initialized_disk()
    {
        var raw = TestDisks.UsbStick() with { Style = PartitionStyle.Raw };

        Assert.False(SafetyPolicy.Evaluate(DiskOperation.CreatePartition, raw).IsAllowed);
        Assert.Equal(ConfirmationLevel.Simple, SafetyPolicy.Evaluate(DiskOperation.CreatePartition, TestDisks.UsbStick()).Confirmation);
    }

    [Theory]
    [InlineData("CLEAN DISK 2", true)]
    [InlineData("  clean disk 2 ", true)]
    [InlineData("CLEAN DISK 20", false)]
    [InlineData("CLEAN DISK", false)]
    [InlineData("", false)]
    public void Phrase_matching_is_exact_apart_from_case_and_spacing(string typed, bool expected)
    {
        Assert.Equal(expected, SafetyPolicy.PhraseMatches("CLEAN DISK 2", typed));
    }

    [Fact]
    public void Disk_identity_detects_a_different_disk_at_the_same_number()
    {
        var selected = TestDisks.UsbStick().Identity;
        var swapped = TestDisks.UsbStick() with { UniqueId = "USB-9999" };

        Assert.True(SafetyPolicy.IsSameDisk(selected, TestDisks.UsbStick()));
        Assert.False(SafetyPolicy.IsSameDisk(selected, swapped));
    }
}
