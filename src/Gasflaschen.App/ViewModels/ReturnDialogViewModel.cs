using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gasflaschen.Core.Abstractions;
using Gasflaschen.Core.Calculations;
using Gasflaschen.Core.Models;

namespace Gasflaschen.App.ViewModels;

/// <summary>Dialog „Rückgabe buchen“.</summary>
public partial class ReturnDialogViewModel(
    ICustomerRepository customerRepository,
    ICylinderTypeRepository typeRepository,
    IMovementRepository movementRepository,
    TimeProvider timeProvider) : DialogViewModelBase
{
    private IReadOnlyList<Movement> _movements = [];
    private IReadOnlyList<CylinderType> _types = [];

    public override string Title => "Rückgabe buchen";

    [ObservableProperty]
    private IReadOnlyList<Customer> _customers = [];

    [ObservableProperty]
    private Customer? _selectedCustomer;

    [ObservableProperty]
    private DateTime? _date;

    [ObservableProperty]
    private ObservableCollection<ReturnRowViewModel> _rows = [];

    [ObservableProperty]
    private string _note = string.Empty;

    [ObservableProperty]
    private string _infoText = "Bitte einen Kunden auswählen.";

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    public async Task InitializeAsync(int? customerId)
    {
        Customers = await customerRepository.GetAllAsync();
        _types = await typeRepository.GetAllAsync();
        Date = timeProvider.GetLocalNow().Date;

        if (customerId is { } id)
            SelectedCustomer = Customers.FirstOrDefault(c => c.Id == id);
    }

    partial void OnSelectedCustomerChanged(Customer? value) => _ = LoadCustomerSafeAsync(value);

    partial void OnDateChanged(DateTime? value) => UpdateInfo();

    private async Task LoadCustomerSafeAsync(Customer? customer)
    {
        try
        {
            IReadOnlyList<Movement> loaded = [];
            if (customer is not null)
                loaded = await movementRepository.GetForCustomerAsync(customer.Id);

            if (SelectedCustomer?.Id != customer?.Id)
                return; // Auswahl hat sich inzwischen geändert

            ShowOpenCylinders(loaded);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Die Bewegungen des Kunden konnten nicht geladen werden: {ex.Message}";
        }
    }

    private void ShowOpenCylinders(IReadOnlyList<Movement> movements)
    {
        _movements = movements;
        ErrorMessage = string.Empty;

        var names = _types.ToDictionary(t => t.Id);
        var rows = StockCalculator.StockAtEndOfByType(movements, DateOnly.MaxValue)
            .Where(kv => kv.Value > 0)
            .Select(kv => new ReturnRowViewModel(
                names.GetValueOrDefault(kv.Key) ?? new CylinderType { Id = kv.Key, Name = $"Flaschenart {kv.Key}" },
                kv.Value))
            .OrderBy(r => r.TypeName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        foreach (var row in rows)
            row.PropertyChanged += (_, _) => UpdateInfo();

        Rows = new ObservableCollection<ReturnRowViewModel>(rows);
        UpdateInfo();
    }

    private void UpdateInfo()
    {
        if (SelectedCustomer is not { } customer)
        {
            InfoText = "Bitte einen Kunden auswählen.";
            return;
        }

        if (Rows.Count == 0)
        {
            InfoText = $"{customer.Name} hat keine offenen Flaschen.";
            return;
        }

        var stock = Rows.Sum(r => r.Stock);
        var returning = Rows.Sum(r => r.ParsedQuantity ?? 0);
        var remaining = stock - returning;

        InfoText = $"{customer.Name} hat nach dieser Buchung {remaining} {Bottles(remaining)}.";
        if (returning > 0 && Date is { } date)
        {
            InfoText += $" Die {returning} zurückgegebenen {Bottles(returning)} zählen bis einschließlich " +
                        $"{date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)} als Miettage.";
        }
    }

    [RelayCommand]
    private void ReturnAll()
    {
        foreach (var row in Rows)
            row.QuantityText = row.Stock.ToString();
    }

    [RelayCommand]
    private void Cancel() => RequestClose();

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = string.Empty;

        var customer = SelectedCustomer;
        if (customer is null)
        {
            ErrorMessage = "Bitte einen Kunden auswählen.";
            return;
        }

        if (Date is not { } date)
        {
            ErrorMessage = "Bitte ein Rückgabedatum wählen.";
            return;
        }

        var newMovements = new List<Movement>();
        foreach (var row in Rows)
        {
            if (row.ParsedQuantity is not { } quantity)
            {
                ErrorMessage = $"Ungültige Anzahl bei „{row.TypeName}“. Bitte eine ganze Zahl eingeben.";
                return;
            }

            if (quantity == 0)
                continue;

            var movement = new Movement
            {
                CustomerId = customer.Id,
                CylinderTypeId = row.Type.Id,
                Kind = MovementKind.Return,
                Quantity = quantity,
                Date = DateOnly.FromDateTime(date),
                Note = NullIfEmpty(Note),
                CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime,
            };

            var error = MovementValidator.Validate(_movements, movement);
            if (error is not null)
            {
                ErrorMessage = $"{row.TypeName}: {error}";
                return;
            }

            newMovements.Add(movement);
        }

        if (newMovements.Count == 0)
        {
            ErrorMessage = "Bitte mindestens eine zurückgegebene Flasche eintragen.";
            return;
        }

        try
        {
            await movementRepository.AddRangeAsync(newMovements);
            HasChanges = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Die Rückgabe konnte nicht gespeichert werden: {ex.Message}";
            return;
        }

        RequestClose();
    }
}
