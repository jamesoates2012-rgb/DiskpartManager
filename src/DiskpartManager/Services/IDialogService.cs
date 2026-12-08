using DiskpartManager.Core.Models;
using DiskpartManager.Core.Safety;
using DiskpartManager.Core.Scripting;

namespace DiskpartManager.Services;

public sealed record CreatePartitionRequest(ulong? SizeMb, FormatOptions? Format);

public sealed record CleanRequest(bool SecureErase, PartitionStyle? ConvertTo, FormatOptions? CreateAndFormat);

public sealed record ConfirmationRequest(string Title, string Summary, SafetyVerdict Verdict, string Script);

public interface IDialogService
{
    CreatePartitionRequest? AskCreatePartition(DiskInfo disk, ulong freeBytes, IReadOnlySet<char> usedLetters);

    FormatOptions? AskFormat(DiskInfo disk, PartitionInfo partition, IReadOnlySet<char> usedLetters);

    CleanRequest? AskClean(DiskInfo disk, IReadOnlySet<char> usedLetters);

    bool Confirm(ConfirmationRequest request);

    void ShowError(string title, string message);
}
