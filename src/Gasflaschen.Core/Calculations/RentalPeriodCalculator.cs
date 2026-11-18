using Gasflaschen.Core.Models;

namespace Gasflaschen.Core.Calculations;

/// <summary>Zerlegt die Bewegungen eines Kunden in Zeiträume mit gleichbleibendem Bestand.</summary>
public static class RentalPeriodCalculator
{
    /// <param name="movements">Bewegungen eines Kunden (alle Flaschenarten).</param>
    /// <param name="from">Optional: Zeiträume werden nicht vor diesem Tag ausgewiesen.</param>
    /// <param name="to">Optional: Zeiträume werden nicht nach diesem Tag ausgewiesen; ohne Angabe bleibt der aktuelle Bestand offen.</param>
    public static IReadOnlyList<StockPeriod> Calculate(
        IEnumerable<Movement> movements, DateOnly? from = null, DateOnly? to = null)
    {
        var active = movements.Where(m => !m.IsCancelled && m.Quantity > 0).ToList();
        if (active.Count == 0)
            return [];

        // Der abrechenbare Bestand kann sich am Tag einer Bewegung und am Folgetag ändern.
        var changeDays = active
            .SelectMany(m => new[] { m.Date, m.Date.AddDays(1) })
            .Distinct()
            .Order()
            .ToList();

        var raw = new List<StockPeriod>();
        for (var i = 0; i < changeDays.Count; i++)
        {
            var quantity = StockCalculator.BillableStockOn(active, changeDays[i]);
            if (quantity <= 0)
                continue;

            DateOnly? end = i + 1 < changeDays.Count ? changeDays[i + 1].AddDays(-1) : null;
            raw.Add(new StockPeriod(changeDays[i], end, quantity));
        }

        // Aneinandergrenzende Zeiträume mit gleichem Bestand zusammenfassen.
        var merged = new List<StockPeriod>();
        foreach (var period in raw)
        {
            if (merged.Count > 0
                && merged[^1].End is { } lastEnd
                && lastEnd.AddDays(1) == period.Start
                && merged[^1].Quantity == period.Quantity)
            {
                merged[^1] = merged[^1] with { End = period.End };
            }
            else
            {
                merged.Add(period);
            }
        }

        // Auf den gewünschten Zeitraum zuschneiden.
        var result = new List<StockPeriod>();
        foreach (var period in merged)
        {
            var start = from is { } f && f > period.Start ? f : period.Start;
            var end = period.End;
            if (to is { } t)
                end = end is { } e ? (e < t ? e : t) : t;

            if (end is { } finalEnd && start > finalEnd)
                continue;

            result.Add(period with { Start = start, End = end });
        }

        return result;
    }
}
