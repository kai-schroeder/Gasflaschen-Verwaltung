namespace Gasflaschen.Core.Models;

/// <summary>Art einer Bestandsbewegung beim Kunden.</summary>
public enum MovementKind
{
    /// <summary>Ausgabe: Der Kunde erhält Flaschen.</summary>
    Issue = 1,

    /// <summary>Rückgabe: Der Kunde gibt Flaschen zurück.</summary>
    Return = 2
}
