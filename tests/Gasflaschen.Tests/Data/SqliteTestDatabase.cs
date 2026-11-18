using Gasflaschen.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Gasflaschen.Tests.Data;

/// <summary>SQLite-In-Memory-Datenbank für Tests (Verbindung bleibt geöffnet, solange das Objekt lebt).</summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public IDbContextFactory<GasflaschenDbContext> Factory { get; }

    public SqliteTestDatabase()
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder<GasflaschenDbContext>().UseSqlite(_connection).Options;
        Factory = new FixedFactory(options);

        using var db = Factory.CreateDbContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private sealed class FixedFactory(DbContextOptions<GasflaschenDbContext> options) : IDbContextFactory<GasflaschenDbContext>
    {
        public GasflaschenDbContext CreateDbContext() => new(options);
    }
}
