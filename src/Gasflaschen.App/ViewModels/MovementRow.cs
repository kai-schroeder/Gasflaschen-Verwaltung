using System.Globalization;
using Gasflaschen.Core.Models;

namespace Gasflaschen.App.ViewModels;

/// <summary>Anzeigezeile einer Bewegung.</summary>
/// <param name="StockAfterText">Optional: Gesamtbestand des Kunden nach dieser Bewegung.</param>
public sealed record MovementRow(Movement Movement, string CustomerName, string CylinderTypeName, string StockAfterText = "")
{
    public bool IsCancelled => Movement.IsCancelled;
    public string DateText => Movement.Date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
    public string KindText => Movement.Kind == MovementKind.Issue ? "Ausgabe" : "Rückgabe";
    public string QuantityText => (Movement.Kind == MovementKind.Issue ? "+" : "−") + Movement.Quantity;
    public string Note => Movement.Note ?? string.Empty;
    public string StatusText => IsCancelled ? "Storniert" : string.Empty;
}

/// <summary>Bestand einer Flaschenart beim Kunden.</summary>
public sealed record StockRow(string TypeName, int Quantity);
