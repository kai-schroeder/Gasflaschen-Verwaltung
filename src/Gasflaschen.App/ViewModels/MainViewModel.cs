using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace Gasflaschen.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IServiceProvider _services;

    public MainViewModel(IServiceProvider services)
    {
        _services = services;
        NavItems =
        [
            new NavItem("Ausleihen", typeof(MovementsViewModel)),
            new NavItem("Kunden", typeof(CustomersViewModel)),
            new NavItem("Rechnungstext", typeof(InvoiceTextViewModel)),
            new NavItem("Flaschenarten", typeof(CylinderTypesViewModel)),
        ];
    }

    public IReadOnlyList<NavItem> NavItems { get; }

    [ObservableProperty]
    private ViewModelBase? _currentViewModel;

    /// <summary>Zeigt nach dem Start die erste Ansicht.</summary>
    public Task InitializeAsync() => NavigateAsync(NavItems[0]);

    [RelayCommand]
    private async Task NavigateAsync(NavItem? item)
    {
        if (item is null)
            return;

        // Jede Ansicht wird beim Öffnen neu erzeugt und lädt aktuelle Daten.
        var viewModel = (ViewModelBase)_services.GetRequiredService(item.ViewModelType);
        await viewModel.LoadAsync();
        CurrentViewModel = viewModel;

        foreach (var nav in NavItems)
            nav.IsActive = ReferenceEquals(nav, item);
    }
}
