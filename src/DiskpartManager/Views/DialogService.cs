using System.Windows;
using DiskpartManager.Core.Models;
using DiskpartManager.Core.Scripting;
using DiskpartManager.Services;

namespace DiskpartManager.Views;

public sealed class DialogService(Window owner) : IDialogService
{
    public CreatePartitionRequest? AskCreatePartition(DiskInfo disk, ulong freeBytes, IReadOnlySet<char> usedLetters)
    {
        var dialog = new CreatePartitionDialog(disk, freeBytes, usedLetters) { Owner = owner };
        return dialog.ShowDialog() == true ? dialog.Result : null;
    }

    public FormatOptions? AskFormat(DiskInfo disk, PartitionInfo partition, IReadOnlySet<char> usedLetters)
    {
        var dialog = new FormatDialog(disk, partition, usedLetters) { Owner = owner };
        return dialog.ShowDialog() == true ? dialog.Result : null;
    }

    public CleanRequest? AskClean(DiskInfo disk, IReadOnlySet<char> usedLetters)
    {
        var dialog = new CleanDialog(disk, usedLetters) { Owner = owner };
        return dialog.ShowDialog() == true ? dialog.Result : null;
    }

    public bool Confirm(ConfirmationRequest request) =>
        new ConfirmDialog(request) { Owner = owner }.ShowDialog() == true;

    public void ShowError(string title, string message) =>
        MessageBox.Show(owner, message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
}
