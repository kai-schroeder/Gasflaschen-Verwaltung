using Gasflaschen.Core.Calculations;

namespace Gasflaschen.Core.Text;

/// <summary>Strukturiertes Ergebnis für den Rechnungstext (Grundlage für Text, PDF, Excel-Export …).</summary>
/// <param name="Periods">Zeiträume mit unverändertem Bestand.</param>
/// <param name="StockLines">Gesamtbestand je Flaschenart.</param>
/// <param name="StockHeading">Überschrift der Bestandsaufzählung.</param>
/// <param name="TotalRentalDays">Summe der Miettage aller abgeschlossenen Zeiträume.</param>
public sealed record InvoiceTextResult(
    IReadOnlyList<StockPeriod> Periods,
    IReadOnlyList<StockLine> StockLines,
    string StockHeading,
    int TotalRentalDays);

/// <summary>Bestand einer Flaschenart.</summary>
public sealed record StockLine(string CylinderTypeName, int Quantity);
