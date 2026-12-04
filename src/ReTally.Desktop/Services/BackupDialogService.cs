using Microsoft.Win32;

namespace ReTally.Desktop.Services;

public interface IBackupDialogService
{
    /// <summary>Returns the chosen backup file, or null when the user cancels.</summary>
    string? ChooseDestination(string suggestedFileName);
}

internal sealed class BackupDialogService : IBackupDialogService
{
    public string? ChooseDestination(string suggestedFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Back up ReTally database",
            Filter = "ReTally database (*.db)|*.db",
            DefaultExt = ".db",
            AddExtension = true,
            FileName = suggestedFileName,
            OverwritePrompt = true,
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
