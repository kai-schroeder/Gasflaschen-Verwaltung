using Gasflaschen.Core.Models;

namespace Gasflaschen.Core.Calculations;

/// <summary>
/// Bestandsberechnung aus Bewegungen. Stornierte Bewegungen werden ignoriert.
/// Die übergebenen Bewegungen sollten zu einem Kunden gehören.
/// </summary>
public static class StockCalculator
{
    /// <summary>
    /// Bestand, für den am Tag <paramref name="day"/> Miete anfällt (alle Flaschenarten zusammen).
    /// Ausgabetag und Rückgabetag zählen jeweils als Miettag: Eine am Tag X zurückgegebene
    /// Flasche ist am Tag X noch mitgezählt.
    /// <para>
    /// Tausch: Werden am selben Tag Flaschen zurückgegeben und andere ausgegeben (z. B. Wechsel der
    /// Flaschengröße), ersetzen die neuen Flaschen die zurückgegebenen. Der Bestand bleibt dann unverändert
    /// und es entsteht kein doppelter Miettag. Nur Flaschen, die schon vor diesem Tag beim Kunden waren,
    /// können getauscht werden; eine am selben Tag ausgegebene und zurückgegebene Flasche zählt als ein Miettag.
    /// </para>
    /// </summary>
    public static int BillableStockOn(IEnumerable<Movement> movements, DateOnly day)
    {
        var active = movements.Where(m => !m.IsCancelled).ToList();

        var opening = Sum(active, m => m.Date < day);
        var issued = active.Where(m => m.Kind == MovementKind.Issue && m.Date == day).Sum(m => m.Quantity);
        var returned = active.Where(m => m.Kind == MovementKind.Return && m.Date == day).Sum(m => m.Quantity);

        var exchanged = Math.Min(issued, Math.Min(returned, Math.Max(opening, 0)));
        return opening + issued - exchanged;
    }

    /// <summary>Bestand nach Tagesabschluss: Rückgaben dieses Tages sind bereits abgezogen.</summary>
    public static int StockAtEndOf(IEnumerable<Movement> movements, DateOnly day) =>
        Sum(movements, m => m.Date <= day);

    /// <summary><see cref="StockAtEndOf"/> je Flaschenart (Schlüssel: CylinderTypeId).</summary>
    public static IReadOnlyDictionary<int, int> StockAtEndOfByType(IEnumerable<Movement> movements, DateOnly day) =>
        ByType(movements, m => m.Date <= day);

    private static int Sum(IEnumerable<Movement> movements, Func<Movement, bool> counts) =>
        movements.Where(m => !m.IsCancelled && counts(m)).Sum(Signed);

    private static IReadOnlyDictionary<int, int> ByType(IEnumerable<Movement> movements, Func<Movement, bool> counts) =>
        movements.Where(m => !m.IsCancelled && counts(m))
                 .GroupBy(m => m.CylinderTypeId)
                 .ToDictionary(g => g.Key, g => g.Sum(Signed));

    private static int Signed(Movement m) => m.Kind == MovementKind.Issue ? m.Quantity : -m.Quantity;
}
