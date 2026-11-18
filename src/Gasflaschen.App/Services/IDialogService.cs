namespace Gasflaschen.App.Services;

/// <summary>Meldungen und Dialoge. Über die Schnittstelle bleiben ViewModels frei von WPF-Typen.</summary>
public interface IDialogService
{
    void ShowError(string message);
    bool Confirm(string message, string title);

    /// <summary>Öffnet den Dialog „Neue Ausleihe“. Liefert <c>true</c>, wenn etwas gespeichert wurde.</summary>
    Task<bool> ShowIssueDialogAsync(int? customerId);

    /// <summary>Öffnet den Dialog „Rückgabe buchen“. Liefert <c>true</c>, wenn etwas gespeichert wurde.</summary>
    Task<bool> ShowReturnDialogAsync(int? customerId);
}
