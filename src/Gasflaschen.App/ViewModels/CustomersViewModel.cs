using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gasflaschen.App.Services;
using Gasflaschen.Core.Abstractions;
using Gasflaschen.Core.Calculations;
using Gasflaschen.Core.Models;

namespace Gasflaschen.App.ViewModels;

public partial class CustomersViewModel(
    ICustomerRepository repository,
    ICylinderTypeRepository typeRepository,
    IMovementRepository movementRepository,
    IDialogService dialogs) : ViewModelBase
{
    private Dictionary<int, string> _typeNames = [];

    [ObservableProperty]
    private ObservableCollection<Customer> _customers = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormTitle))]
    [NotifyCanExecuteChangedFor(nameof(BookIssueCommand), nameof(BookReturnCommand))]
    private Customer? _selectedCustomer;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _customerNumber = string.Empty;

    [ObservableProperty]
    private string _contactPerson = string.Empty;

    [ObservableProperty]
    private string _phone = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<StockRow> _stockRows = [];

    [ObservableProperty]
    private IReadOnlyList<MovementRow> _movementRows = [];

    public string FormTitle => SelectedCustomer is null ? "Neuer Kunde" : SelectedCustomer.Name;

    public override async Task LoadAsync()
    {
        var types = await typeRepository.GetAllAsync();
        _typeNames = types.ToDictionary(t => t.Id, t => t.Name);
        await ReloadAsync(selectId: null);
    }

    private async Task ReloadAsync(int? selectId)
    {
        var all = await repository.GetAllAsync();
        Customers = new ObservableCollection<Customer>(all);
        SelectedCustomer = selectId is { } id ? Customers.FirstOrDefault(c => c.Id == id) : null;
    }

    partial void OnSelectedCustomerChanged(Customer? value)
    {
        Name = value?.Name ?? string.Empty;
        CustomerNumber = value?.CustomerNumber ?? string.Empty;
        ContactPerson = value?.ContactPerson ?? string.Empty;
        Phone = value?.Phone ?? string.Empty;
        _ = LoadDetailSafeAsync(value);
    }

    private async Task LoadDetailSafeAsync(Customer? customer)
    {
        try
        {
            await LoadDetailAsync(customer);
        }
        catch (Exception ex)
        {
            dialogs.ShowError($"Die Bewegungen des Kunden konnten nicht geladen werden.\n\n{ex.Message}");
        }
    }

    private async Task LoadDetailAsync(Customer? customer)
    {
        if (customer is null)
        {
            StockRows = [];
            MovementRows = [];
            return;
        }

        var movements = await movementRepository.GetForCustomerAsync(customer.Id);
        if (SelectedCustomer?.Id != customer.Id)
            return; // Auswahl hat sich inzwischen geändert

        string TypeName(int id) => _typeNames.GetValueOrDefault(id) ?? $"Flaschenart {id}";

        StockRows = StockCalculator.StockAtEndOfByType(movements, DateOnly.MaxValue)
            .Where(kv => kv.Value > 0)
            .Select(kv => new StockRow(TypeName(kv.Key), kv.Value))
            .OrderBy(r => r.TypeName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var rows = new List<MovementRow>();
        var running = 0;
        foreach (var movement in movements)
        {
            var stockAfter = string.Empty;
            if (!movement.IsCancelled)
            {
                running += movement.Kind == MovementKind.Issue ? movement.Quantity : -movement.Quantity;
                stockAfter = running.ToString();
            }

            rows.Add(new MovementRow(movement, customer.Name, TypeName(movement.CylinderTypeId), stockAfter));
        }

        MovementRows = rows;
    }

    [RelayCommand]
    private void NewCustomer()
    {
        SelectedCustomer = null;
        Name = CustomerNumber = ContactPerson = Phone = string.Empty;
    }

    private bool CanSave() => !string.IsNullOrWhiteSpace(Name);

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        var name = Name.Trim();
        var currentId = SelectedCustomer?.Id;

        if (Customers.Any(c => c.Id != currentId && string.Equals(c.Name, name, StringComparison.CurrentCultureIgnoreCase)))
        {
            dialogs.ShowError($"Einen Kunden mit dem Namen „{name}“ gibt es bereits.");
            return;
        }

        try
        {
            var customer = new Customer
            {
                Id = currentId ?? 0,
                Name = name,
                CustomerNumber = NullIfEmpty(CustomerNumber),
                ContactPerson = NullIfEmpty(ContactPerson),
                Phone = NullIfEmpty(Phone),
            };

            if (currentId is null)
                await repository.AddAsync(customer);
            else
                await repository.UpdateAsync(customer);

            await ReloadAsync(customer.Id);
        }
        catch (Exception ex)
        {
            dialogs.ShowError($"Der Kunde konnte nicht gespeichert werden.\n\n{ex.Message}");
        }
    }

    private bool CanBook() => SelectedCustomer is not null;

    [RelayCommand(CanExecute = nameof(CanBook))]
    private async Task BookIssueAsync()
    {
        if (SelectedCustomer is { } customer && await dialogs.ShowIssueDialogAsync(customer.Id))
            await LoadDetailAsync(customer);
    }

    [RelayCommand(CanExecute = nameof(CanBook))]
    private async Task BookReturnAsync()
    {
        if (SelectedCustomer is { } customer && await dialogs.ShowReturnDialogAsync(customer.Id))
            await LoadDetailAsync(customer);
    }
}
