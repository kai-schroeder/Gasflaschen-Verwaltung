namespace Gasflaschen.Core.Calculations;

/// <summary>Zeitraum, in dem ein Kunde einen unveränderten Flaschenbestand hatte.</summary>
/// <param name="Start">Erster Miettag des Zeitraums.</param>
/// <param name="End">Letzter Miettag; <c>null</c>, wenn der Bestand noch läuft.</param>
/// <param name="Quantity">Anzahl Flaschen in diesem Zeitraum (alle Flaschenarten zusammen).</param>
public sealed record StockPeriod(DateOnly Start, DateOnly? End, int Quantity)
{
    public bool IsOpen => End is null;

    /// <summary>Anzahl Kalendertage inklusive Start- und Endtag; <c>null</c> bei offenem Zeitraum.</summary>
    public int? Days => End is { } end ? end.DayNumber - Start.DayNumber + 1 : null;

    /// <summary>Miettage (Flaschen × Tage); <c>null</c> bei offenem Zeitraum.</summary>
    public int? RentalDays => Days is { } days ? days * Quantity : null;
}
