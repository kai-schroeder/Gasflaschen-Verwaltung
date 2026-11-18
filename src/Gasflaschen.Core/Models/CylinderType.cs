namespace Gasflaschen.Core.Models;

public class CylinderType
{
    public int Id { get; set; }

    /// <summary>Bezeichnung, z. B. "Sauerstoff 10 L".</summary>
    public string Name { get; set; } = string.Empty;
}
