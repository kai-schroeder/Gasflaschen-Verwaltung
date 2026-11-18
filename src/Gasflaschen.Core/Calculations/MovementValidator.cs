using Gasflaschen.Core.Models;

namespace Gasflaschen.Core.Calculations;

/// <summary>Plausibilitätsprüfung vor dem Speichern einer Bewegung.</summary>
public static class MovementValidator
{
    /// <returns>Fehlermeldung oder <c>null</c>, wenn die Buchung zulässig ist.</returns>
    public static string? Validate(IEnumerable<Movement> existing, Movement candidate)
    {
        if (candidate.Quantity <= 0)
            return "Die Anzahl muss mindestens 1 betragen.";

        if (candidate.Kind != MovementKind.Return)
            return null;

        // Nach der Buchung darf der Bestand dieser Flaschenart bei keinem Folgedatum negativ werden
        // (auch nicht durch eine rückdatierte Rückgabe).
        var relevant = existing
            .Where(m => !m.IsCancelled
                        && m.CustomerId == candidate.CustomerId
                        && m.CylinderTypeId == candidate.CylinderTypeId
                        && !(m.Id != 0 && m.Id == candidate.Id))
            .Append(candidate)
            .ToList();

        var checkDays = relevant.Where(m => m.Date >= candidate.Date).Select(m => m.Date).Distinct();
        if (checkDays.Any(day => StockCalculator.StockAtEndOf(relevant, day) < 0))
            return "Es können nicht mehr Flaschen zurückgegeben werden, als der Kunde zu diesem Zeitpunkt hat.";

        return null;
    }

    /// <summary>
    /// Prüft, ob eine Bewegung storniert werden darf. Eine Ausgabe darf nicht storniert werden,
    /// wenn dadurch der Bestand bei späteren Rückgaben negativ würde.
    /// </summary>
    /// <returns>Fehlermeldung oder <c>null</c>, wenn die Stornierung zulässig ist.</returns>
    public static string? ValidateCancellation(IEnumerable<Movement> existing, Movement toCancel)
    {
        if (toCancel.IsCancelled || toCancel.Kind != MovementKind.Issue)
            return null;

        var relevant = existing
            .Where(m => !m.IsCancelled
                        && m.CustomerId == toCancel.CustomerId
                        && m.CylinderTypeId == toCancel.CylinderTypeId
                        && m.Id != toCancel.Id)
            .ToList();

        if (relevant.Select(m => m.Date).Distinct().Any(day => StockCalculator.StockAtEndOf(relevant, day) < 0))
            return "Diese Ausgabe kann nicht storniert werden, weil der Bestand des Kunden sonst bei einer späteren Rückgabe negativ würde. Bitte zuerst die zugehörige Rückgabe stornieren.";

        return null;
    }
}
