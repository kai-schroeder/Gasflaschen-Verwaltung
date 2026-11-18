using Gasflaschen.Data;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Gasflaschen.Tests.Data;

public class DatabaseBackupServiceTests
{
    [Fact]
    public void Sicherung_enthaelt_die_Daten_der_Datenbank()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var dbPath = Path.Combine(dir, "test.db");

        try
        {
            using (var connection = new SqliteConnection($"Data Source={dbPath}"))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "CREATE TABLE t (x INTEGER); INSERT INTO t VALUES (42);";
                command.ExecuteNonQuery();
            }

            var options = new DatabaseOptions(dbPath, Path.Combine(dir, "Backups"));
            var backupPath = new DatabaseBackupService(options).CreateBackup();

            Assert.NotNull(backupPath);
            using var backup = new SqliteConnection($"Data Source={backupPath};Mode=ReadOnly");
            backup.Open();
            using var query = backup.CreateCommand();
            query.CommandText = "SELECT x FROM t;";
            Assert.Equal(42L, (long)query.ExecuteScalar()!);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Ohne_vorhandene_Datenbank_gibt_es_keine_Sicherung()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var options = new DatabaseOptions(Path.Combine(dir, "gibt-es-nicht.db"), Path.Combine(dir, "Backups"));

        Assert.Null(new DatabaseBackupService(options).CreateBackup());
    }
}
