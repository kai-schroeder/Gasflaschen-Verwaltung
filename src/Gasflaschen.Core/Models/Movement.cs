namespace Gasflaschen.Core.Models;

/// <summary>
/// Eine einzelne Bewegung (Ausgabe oder Rückgabe) von Flaschen eines Typs an einen Kunden.
/// Fehlerhafte Buchungen werden storniert und nicht gelöscht.
/// </summary>
public class Movement
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int CylinderTypeId { get; set; }

    /// <summary>Tag der Ausgabe bzw. Rückgabe.</summary>
    public DateOnly Date { get; set; }

    /// <summary>Anzahl der Flaschen, immer positiv.</summary>
    public int Quantity { get; set; }

    public MovementKind Kind { get; set; }
    public string? Note { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    /// <summary>Stornierte Bewegungen bleiben gespeichert, werden aber nicht mitgerechnet.</summary>
    public bool IsCancelled { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancelReason { get; set; }
}
