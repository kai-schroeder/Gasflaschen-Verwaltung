using CommunityToolkit.Mvvm.ComponentModel;
using Gasflaschen.Core.Models;

namespace Gasflaschen.App.ViewModels;

/// <summary>Zeile im Rückgabe-Dialog: eine Flaschenart, die der Kunde noch hat.</summary>
public sealed partial class ReturnRowViewModel(CylinderType type, int stock) : ObservableObject
{
    public CylinderType Type { get; } = type;
    public int Stock { get; } = stock;
    public string TypeName => Type.Name;

    [ObservableProperty]
    private string _quantityText = "0";

    /// <summary>Zurückgegebene Anzahl; leeres Feld zählt als 0, ungültige Eingabe als <c>null</c>.</summary>
    public int? ParsedQuantity
    {
        get
        {
            var text = QuantityText.Trim();
            if (text.Length == 0)
                return 0;
            return int.TryParse(text, out var value) && value >= 0 ? value : null;
        }
    }
}
