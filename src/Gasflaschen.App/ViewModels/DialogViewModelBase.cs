namespace Gasflaschen.App.ViewModels;

/// <summary>Basis für Dialog-ViewModels. Der Dialog schließt sich, wenn <see cref="CloseRequested"/> ausgelöst wird.</summary>
public abstract class DialogViewModelBase : ViewModelBase
{
    public abstract string Title { get; }

    /// <summary>Wurde im Dialog etwas gespeichert? Dann muss die aufrufende Ansicht neu laden.</summary>
    public bool HasChanges { get; protected set; }

    public event Action? CloseRequested;

    protected void RequestClose() => CloseRequested?.Invoke();
}
