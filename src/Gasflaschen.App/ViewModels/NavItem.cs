using CommunityToolkit.Mvvm.ComponentModel;

namespace Gasflaschen.App.ViewModels;

/// <summary>Menüpunkt der Navigation.</summary>
public sealed partial class NavItem(string title, Type viewModelType) : ObservableObject
{
    public string Title { get; } = title;
    public Type ViewModelType { get; } = viewModelType;

    [ObservableProperty]
    private bool _isActive;
}
