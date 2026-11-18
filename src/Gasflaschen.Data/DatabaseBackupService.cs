using Microsoft.Data.Sqlite;

namespace Gasflaschen.Data;

/// <summary>Sicherung der SQLite-Datei über die SQLite-Backup-Funktion (auch bei geöffneter Datenbank sicher).</summary>
public sealed class DatabaseBackupService(DatabaseOptions options)
{
    /// <returns>Pfad der Sicherung oder <c>null</c>, wenn noch keine Datenbank existiert.</returns>
    public string? CreateBackup(string? suffix = null)
    {
        if (!File.Exists(options.DatabasePath))
            return null;

        Directory.CreateDirectory(options.BackupDirectory);

        var name = $"gasflaschen_{DateTime.Now:yyyyMMdd_HHmmss}{(suffix is null ? "" : "_" + suffix)}.db";
        var target = Path.Combine(options.BackupDirectory, name);

        using (var source = new SqliteConnection(new SqliteConnectionStringBuilder
               { DataSource = options.DatabasePath, Mode = SqliteOpenMode.ReadOnly }.ToString()))
        using (var destination = new SqliteConnection(new SqliteConnectionStringBuilder
               { DataSource = target, Mode = SqliteOpenMode.ReadWriteCreate }.ToString()))
        {
            source.Open();
            destination.Open();
            source.BackupDatabase(destination);
        }

        // Dateihandles der Verbindungspools freigeben, damit die Sicherung verschoben/gelöscht werden kann.
        SqliteConnection.ClearAllPools();

        DeleteOldBackups();
        return target;
    }

    private void DeleteOldBackups()
    {
        var old = Directory.GetFiles(options.BackupDirectory, "gasflaschen_*.db")
            .OrderByDescending(Path.GetFileName)
            .Skip(Math.Max(options.BackupsToKeep, 1));

        foreach (var file in old)
            File.Delete(file);
    }
}
