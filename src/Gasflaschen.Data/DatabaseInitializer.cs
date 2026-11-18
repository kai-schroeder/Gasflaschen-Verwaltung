using Microsoft.EntityFrameworkCore;

namespace Gasflaschen.Data;

/// <summary>Legt die Datenbank an bzw. aktualisiert sie beim Programmstart.</summary>
public sealed class DatabaseInitializer(
    IDbContextFactory<GasflaschenDbContext> factory,
    DatabaseOptions options,
    DatabaseBackupService backup)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(options.DatabasePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var existed = File.Exists(options.DatabasePath);

        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();

        // Vor jeder Schemaänderung an einer bestehenden Datenbank wird gesichert.
        if (existed && pending.Count > 0)
            backup.CreateBackup("vor-migration");

        await db.Database.MigrateAsync(cancellationToken);
    }
}
