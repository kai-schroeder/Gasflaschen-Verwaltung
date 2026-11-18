using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gasflaschen.App.Services;
using Gasflaschen.Core.Abstractions;
using Gasflaschen.Core.Calculations;
using Gasflaschen.Core.Models;

namespace Gasflaschen.App.ViewModels;

public partial class MovementsViewModel(
    ICustomerRepository customerRepository,
    ICylinderTypeRepository typeRepository,
    IMovementRepository movementRepository,
    IDialogService dialogs,
    TimeProvider timeProvider) : ViewModelBase
{
    private static readonly Customer AllCustomers = new() { Id = 0, Name = "Alle Kunden" };

    private IReadOnlyList<MovementRow> _allRows = [];

    [ObservableProperty]
    private IReadOnlyList<Customer> _customerFilterItems = [];

    [ObservableProperty]
    private Customer? _selectedFilterCustomer;

    [ObservableProperty]
    private bool _showCancelled;

    [ObservableProperty]
    private IReadOnlyList<MovementRow> _rows = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CancelMovementCommand))]
    private MovementRow? _selectedRow;

    [ObservableProperty]
    private string _summary = string.Empty;

    public override async Task LoadAsync()
    {
        var customers = await customerRepository.GetAllAsync();
        var types = await typeRepository.GetAllAsync();
        var all = await movementRepository.GetAllAsync();

        var customerNames = customers.ToDictionary(c => c.Id, c => c.Name);
        var typeNames = types.ToDictionary(t => t.Id, t => t.Name);

        _allRows = all
            .Select(m => new MovementRow(
                m,
                customerNames.GetValueOrDefault(m.CustomerId) ?? "?",
                typeNames.GetValueOrDefault(m.CylinderTypeId) ?? "?"))
            .ToList();

        var previousId = SelectedFilterCustomer?.Id ?? 0;
        var items = new List<Customer> { AllCustomers };
        items.AddRange(customers);
        CustomerFilterItems = items;
        SelectedFilterCustomer = items.FirstOrDefault(c => c.Id == previousId) ?? AllCustomers;

        var openTotal = StockCalculator.StockAtEndOf(all, DateOnly.MaxValue);
        var customersWithStock = all
            .Where(m => !m.IsCancelled)
            .GroupBy(m => m.CustomerId)
            .Count(g => StockCalculator.StockAtEndOf(g, DateOnly.MaxValue) > 0);
        Summary = $"Offene Flaschen gesamt: {openTotal}   ·   Kunden mit offenen Flaschen: {customersWithStock}";

        ApplyFilter();
    }

    partial void OnSelectedFilterCustomerChanged(Customer? value) => ApplyFilter();

    partial void OnShowCancelledChanged(bool value) => ApplyFilter();

    private int? FilterCustomerId => SelectedFilterCustomer is { Id: > 0 } customer ? customer.Id : null;

    private void ApplyFilter()
    {
        var customerId = FilterCustomerId;
        Rows = _allRows
            .Where(r => (customerId is null || r.Movement.CustomerId == customerId)
                        && (ShowCancelled || !r.IsCancelled))
            .OrderByDescending(r => r.Movement.Date)
            .ThenByDescending(r => r.Movement.Id)
            .ToList();
    }

    [RelayCommand]
    private async Task NewIssueAsync()
    {
        if (await dialogs.ShowIssueDialogAsync(FilterCustomerId))
            await LoadAsync();
    }

    [RelayCommand]
    private async Task NewReturnAsync()
    {
        if (await dialogs.ShowReturnDialogAsync(FilterCustomerId))
            await LoadAsync();
    }

    private bool CanCancelMovement() => SelectedRow is { IsCancelled: false };

    [RelayCommand(CanExecute = nameof(CanCancelMovement))]
    private async Task CancelMovementAsync()
    {
        if (SelectedRow is not { } row)
            return;

        var customerMovements = _allRows
            .Where(r => r.Movement.CustomerId == row.Movement.CustomerId)
            .Select(r => r.Movement)
            .ToList();

        var error = MovementValidator.ValidateCancellation(customerMovements, row.Movement);
        if (error is not null)
        {
            dialogs.ShowError(error);
            return;
        }

        var question = $"{row.KindText} vom {row.DateText} ({row.CustomerName}, {row.CylinderTypeName}, {row.QuantityText}) wirklich stornieren?\n\n" +
                       "Die Buchung bleibt gespeichert, wird aber nicht mehr mitgerechnet.";
        if (!dialogs.Confirm(question, "Buchung stornieren"))
            return;

        await movementRepository.CancelAsync(row.Movement.Id, "Storniert durch Benutzer", timeProvider.GetUtcNow().UtcDateTime);
        await LoadAsync();
    }
}
