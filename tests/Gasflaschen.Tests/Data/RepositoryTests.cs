using Gasflaschen.Core.Calculations;
using Gasflaschen.Core.Models;
using Gasflaschen.Core.Text;
using Gasflaschen.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static Gasflaschen.Tests.TestData;

namespace Gasflaschen.Tests.Data;

public class RepositoryTests
{
    private static async Task<(Customer customer, CylinderType type)> SeedAsync(SqliteTestDatabase database)
    {
        var customer = new Customer { Name = "Muster GmbH" };
        var type = new CylinderType { Name = "Sauerstoff 10 L" };
        await new CustomerRepository(database.Factory).AddAsync(customer);
        await new CylinderTypeRepository(database.Factory).AddAsync(type);
        return (customer, type);
    }

    private static Movement NewMovement(Customer c, CylinderType t, MovementKind kind, int quantity, DateOnly date) => new()
    {
        CustomerId = c.Id,
        CylinderTypeId = t.Id,
        Kind = kind,
        Quantity = quantity,
        Date = date,
        CreatedAtUtc = DateTime.UtcNow,
    };

    [Fact]
    public async Task Kunde_wird_gespeichert_und_sortiert_gelesen()
    {
        using var database = new SqliteTestDatabase();
        var repository = new CustomerRepository(database.Factory);

        await repository.AddAsync(new Customer { Name = "Schlosserei Meyer" });
        await repository.AddAsync(new Customer { Name = "Muster GmbH" });

        var all = await repository.GetAllAsync();
        Assert.Equal(["Muster GmbH", "Schlosserei Meyer"], all.Select(c => c.Name).ToArray());
        Assert.True(all.All(c => c.Id > 0));
    }

    [Fact]
    public async Task Kundenname_ist_ohne_Beachtung_der_Gross_und_Kleinschreibung_eindeutig()
    {
        using var database = new SqliteTestDatabase();
        var repository = new CustomerRepository(database.Factory);
        await repository.AddAsync(new Customer { Name = "Muster GmbH" });

        await Assert.ThrowsAsync<DbUpdateException>(() => repository.AddAsync(new Customer { Name = "MUSTER gmbh" }));
    }

    [Fact]
    public async Task Bewegung_wird_mit_Datum_und_Art_gespeichert()
    {
        using var database = new SqliteTestDatabase();
        var (customer, type) = await SeedAsync(database);
        var movements = new MovementRepository(database.Factory);

        await movements.AddAsync(NewMovement(customer, type, MovementKind.Issue, 2, Nov(1)));

        var loaded = (await movements.GetForCustomerAsync(customer.Id)).Single();
        Assert.Equal(Nov(1), loaded.Date);
        Assert.Equal(MovementKind.Issue, loaded.Kind);
        Assert.Equal(2, loaded.Quantity);
    }

    [Fact]
    public async Task Menge_null_wird_von_der_Datenbank_abgelehnt()
    {
        using var database = new SqliteTestDatabase();
        var (customer, type) = await SeedAsync(database);
        var movements = new MovementRepository(database.Factory);

        await Assert.ThrowsAsync<DbUpdateException>(
            () => movements.AddAsync(NewMovement(customer, type, MovementKind.Issue, 0, Nov(1))));
    }

    [Fact]
    public async Task Stornierte_Bewegung_bleibt_gespeichert_zaehlt_aber_nicht_mit()
    {
        using var database = new SqliteTestDatabase();
        var (customer, type) = await SeedAsync(database);
        var movements = new MovementRepository(database.Factory);
        await movements.AddAsync(NewMovement(customer, type, MovementKind.Issue, 2, Nov(1)));
        var wrong = NewMovement(customer, type, MovementKind.Issue, 5, Nov(2));
        await movements.AddAsync(wrong);

        await movements.CancelAsync(wrong.Id, "Tippfehler", DateTime.UtcNow);

        var loaded = await movements.GetForCustomerAsync(customer.Id);
        Assert.Equal(2, loaded.Count);
        Assert.Equal(2, StockCalculator.StockAtEndOf(loaded, Nov(30)));
    }

    [Fact]
    public async Task Rechnungstext_aus_gespeicherten_Bewegungen()
    {
        using var database = new SqliteTestDatabase();
        var (customer, type) = await SeedAsync(database);
        var movements = new MovementRepository(database.Factory);
        await movements.AddAsync(NewMovement(customer, type, MovementKind.Issue, 2, Nov(1)));
        await movements.AddAsync(NewMovement(customer, type, MovementKind.Issue, 1, Nov(4)));

        var generator = new InvoiceTextGenerator("\n");
        var types = await new CylinderTypeRepository(database.Factory).GetAllAsync();
        var result = generator.Build(await movements.GetForCustomerAsync(customer.Id), types, Nov(12));

        Assert.Equal(
        [
            "Bestand vom 01.11.2026 - 03.11.2026: 2 Flaschen = 6 Miettage",
            "Bestand ab 04.11.2026: 3 Flaschen",
            "",
            "Gesamtbestand aktuell:",
            "• 3 Flaschen Sauerstoff 10 L",
        ], generator.FormatLines(result).ToArray());
    }

    [Fact]
    public async Task Mehrere_Bewegungen_werden_gemeinsam_gespeichert()
    {
        using var database = new SqliteTestDatabase();
        var (customer, type) = await SeedAsync(database);
        var movements = new MovementRepository(database.Factory);

        await movements.AddRangeAsync(
        [
            NewMovement(customer, type, MovementKind.Issue, 3, Nov(1)),
            NewMovement(customer, type, MovementKind.Return, 2, Nov(5)),
        ]);

        Assert.Equal(2, (await movements.GetForCustomerAsync(customer.Id)).Count);
    }
}
