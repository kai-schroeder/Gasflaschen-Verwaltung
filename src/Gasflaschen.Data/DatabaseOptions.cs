namespace Gasflaschen.Data;

/// <param name="DatabasePath">Pfad der SQLite-Datei.</param>
/// <param name="BackupDirectory">Ordner für automatische Sicherungen.</param>
/// <param name="BackupsToKeep">Anzahl der aufbewahrten Sicherungen.</param>
public sealed record DatabaseOptions(string DatabasePath, string BackupDirectory, int BackupsToKeep = 30)
{
    /// <summary>Standard: %LOCALAPPDATA%\GasflaschenVerwaltung (lokale Platte, kein Cloud-Ordner).</summary>
    public static DatabaseOptions Default()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GasflaschenVerwaltung");

        return new DatabaseOptions(
            Path.Combine(root, "gasflaschen.db"),
            Path.Combine(root, "Backups"));
    }
}
