using CommunityToolkit.Mvvm.ComponentModel;

namespace Gasflaschen.App.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    /// <summary>Wird beim Öffnen der Ansicht aufgerufen und lädt die Daten.</summary>
    public virtual Task LoadAsync() => Task.CompletedTask;

    protected static string? NullIfEmpty(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    protected static string Bottles(int quantity) => quantity == 1 ? "Flasche" : "Flaschen";
}
