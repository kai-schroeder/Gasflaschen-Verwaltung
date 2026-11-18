using Gasflaschen.Core.Models;

namespace Gasflaschen.Tests;

internal static class TestData
{
    public const int Sauerstoff = 1;
    public const int Acetylen = 2;
    public const int Argon = 3;

    private static int _nextId = 1;

    public static readonly CylinderType[] Types =
    [
        new() { Id = Sauerstoff, Name = "Sauerstoff 10 L" },
        new() { Id = Acetylen, Name = "Acetylen 10 L" },
        new() { Id = Argon, Name = "Argon 10 L" },
    ];

    /// <summary>Datum im November 2026.</summary>
    public static DateOnly Nov(int day) => new(2026, 11, day);

    public static Movement Issue(int quantity, DateOnly date, int type = Sauerstoff, int customer = 1) =>
        Create(MovementKind.Issue, quantity, date, type, customer);

    public static Movement Return(int quantity, DateOnly date, int type = Sauerstoff, int customer = 1) =>
        Create(MovementKind.Return, quantity, date, type, customer);

    private static Movement Create(MovementKind kind, int quantity, DateOnly date, int type, int customer) => new()
    {
        Id = _nextId++,
        CustomerId = customer,
        CylinderTypeId = type,
        Date = date,
        Quantity = quantity,
        Kind = kind,
    };
}
