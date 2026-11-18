using System.Globalization;
using Gasflaschen.Core.Calculations;
using Gasflaschen.Core.Models;

namespace Gasflaschen.Core.Text;

/// <summary>Erzeugt den Rechnungstext (Bestand und Miettage) für einen Kunden.</summary>
public sealed class InvoiceTextGenerator
{
    private static readonly StringComparer NameComparer =
        StringComparer.Create(new CultureInfo("de-DE"), ignoreCase: true);

    private readonly string _newLine;

    /// <param name="newLine">Zeilenumbruch für <see cref="Format"/>; Standard: <see cref="Environment.NewLine"/>.</param>
    public InvoiceTextGenerator(string? newLine = null) => _newLine = newLine ?? Environment.NewLine;

    /// <summary>Berechnet Zeiträume und Gesamtbestand.</summary>
    /// <param name="movements">Bewegungen eines Kunden (alle Flaschenarten).</param>
    /// <param name="types">Flaschenarten, um Namen aufzulösen.</param>
    /// <param name="today">Heutiges Datum (für „Gesamtbestand aktuell“).</param>
    /// <param name="from">Optional: Beginn des Abrechnungszeitraums.</param>
    /// <param name="to">Optional: Ende des Abrechnungszeitraums; ohne Angabe läuft der aktuelle Bestand offen weiter.</param>
    public InvoiceTextResult Build(
        IEnumerable<Movement> movements,
        IEnumerable<CylinderType> types,
        DateOnly today,
        DateOnly? from = null,
        DateOnly? to = null)
    {
        var list = movements.ToList();
        var periods = RentalPeriodCalculator.Calculate(list, from, to);

        // Gesamtbestand: Flaschen, die der Kunde am Ende des Stichtags (bzw. heute) hat.
        var stockByType = StockCalculator.StockAtEndOfByType(list, to ?? today);

        var names = types.ToDictionary(t => t.Id, t => t.Name);
        var stockLines = stockByType
            .Where(kv => kv.Value > 0)
            .Select(kv => new StockLine(names.GetValueOrDefault(kv.Key) ?? $"Flaschenart {kv.Key}", kv.Value))
            .OrderBy(l => l.CylinderTypeName, NameComparer)
            .ToList();

        var heading = to is { } stichtag
            ? $"Gesamtbestand zum {FormatDate(stichtag)}:"
            : "Gesamtbestand aktuell:";

        return new InvoiceTextResult(periods, stockLines, heading, periods.Sum(p => p.RentalDays ?? 0));
    }

    /// <summary>Einzelne Textzeilen (Zeiträume, Leerzeile, Überschrift, Aufzählung).</summary>
    public IReadOnlyList<string> FormatLines(InvoiceTextResult result)
    {
        var lines = result.Periods.Select(FormatPeriod).ToList();

        if (result.StockLines.Count > 0)
        {
            if (lines.Count > 0)
                lines.Add(string.Empty);

            lines.Add(result.StockHeading);
            lines.AddRange(result.StockLines.Select(l => $"• {l.Quantity} {Bottles(l.Quantity)} {l.CylinderTypeName}"));
        }

        return lines;
    }

    /// <summary>Gesamter Text zum Kopieren.</summary>
    public string Format(InvoiceTextResult result)
    {
        var lines = FormatLines(result);
        return lines.Count == 0 ? "(Keine Bestände gefunden)" : string.Join(_newLine, lines);
    }

    private static string FormatPeriod(StockPeriod p)
    {
        var bottles = $"{p.Quantity} {Bottles(p.Quantity)}";

        if (p.End is not { } end)
            return $"Bestand ab {FormatDate(p.Start)}: {bottles}";

        var rentalDays = p.RentalDays!.Value;
        var days = $"{rentalDays} {(rentalDays == 1 ? "Miettag" : "Miettage")}";

        return p.Start == end
            ? $"Bestand am {FormatDate(p.Start)}: {bottles} = {days}"
            : $"Bestand vom {FormatDate(p.Start)} - {FormatDate(end)}: {bottles} = {days}";
    }

    private static string Bottles(int quantity) => quantity == 1 ? "Flasche" : "Flaschen";

    private static string FormatDate(DateOnly date) => date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
}
