using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gasflaschen.Core.Abstractions;
using Gasflaschen.Core.Calculations;
using Gasflaschen.Core.Models;

namespace Gasflaschen.App.ViewModels;

/// <summary>Dialog „Neue Ausleihe erfassen“.</summary>
public partial class IssueDialogViewModel(
    ICustomerRepository customerRepository,
    ICylinderTypeRepository typeRepository,
    IMovementRepository movementRepository,
    TimeProvider timeProvider) : DialogViewModelBase
{
    private IReadOnlyList<Movement> _movements = [];

    public override string Title => "Neue Ausleihe erfassen";

    [ObservableProperty]
    private IReadOnlyList<Customer> _customers = [];

    [ObservableProperty]
    private IReadOnlyList<CylinderType> _cylinderTypes = [];

    [ObservableProperty]
    private Customer? _selectedCustomer;

    [ObservableProperty]
    private CylinderType? _selectedType;

    [ObservableProperty]
    private string _quantityText = "1";

    [ObservableProperty]
    private DateTime? _date;

    [ObservableProperty]
    private string _note = string.Empty;

    [ObservableProperty]
    private string _infoText = "Bitte einen Kunden auswählen.";

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _confirmationMessage = string.Empty;

    public async Task InitializeAsync(int? customerId)
    {
        Customers = await customerRepository.GetAllAsync();
        CylinderTypes = await typeRepository.GetAllAsync();
        Date = timeProvider.GetLocalNow().Date;

        if (customerId is { } id)
            SelectedCustomer = Customers.FirstOrDefault(c => c.Id == id);
    }

    partial void OnSelectedCustomerChanged(Customer? value) => _ = LoadMovementsAsync(value);

    partial void OnSelectedTypeChanged(CylinderType? value) => UpdateInfo();

    partial void OnQuantityTextChanged(string value) => UpdateInfo();

    private async Task LoadMovementsAsync(Customer? customer)
    {
        try
        {
            IReadOnlyList<Movement> loaded = [];
            if (customer is not null)
                loaded = await movementRepository.GetForCustomerAsync(customer.Id);

            if (SelectedCustomer?.Id != customer?.Id)
                return; // Auswahl hat sich inzwischen geändert

            _movements = loaded;
            UpdateInfo();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Die Bewegungen des Kunden konnten nicht geladen werden: {ex.Message}";
        }
    }

    private bool TryParseQuantity(out int quantity) => int.TryParse(QuantityText.Trim(), out quantity);

    private void UpdateInfo()
    {
        if (SelectedCustomer is not { } customer)
        {
            InfoText = "Bitte einen Kunden auswählen.";
            return;
        }

        var total = StockCalculator.StockAtEndOf(_movements, DateOnly.MaxValue);
        var added = TryParseQuantity(out var quantity) && quantity > 0 ? quantity : 0;

        if (SelectedType is { } type)
        {
            var before = StockCalculator.StockAtEndOfByType(_movements, DateOnly.MaxValue).GetValueOrDefault(type.Id);
            var after = total + added;
            InfoText = $"{customer.Name} hat nach dieser Buchung {after} {Bottles(after)} – " +
                       $"davon {before + added} × {type.Name} (bisher {before}).";
        }
        else
        {
            InfoText = $"{customer.Name} hat aktuell {total} {Bottles(total)}.";
        }
    }

    [RelayCommand]
    private Task SaveAsync() => SaveCoreAsync(closeAfter: true);

    [RelayCommand]
    private Task SaveAndNextAsync() => SaveCoreAsync(closeAfter: false);

    [RelayCommand]
    private void Cancel() => RequestClose();

    private async Task SaveCoreAsync(bool closeAfter)
    {
        ErrorMessage = string.Empty;
        ConfirmationMessage = string.Empty;

        var customer = SelectedCustomer;
        var type = SelectedType;

        if (customer is null)
        {
            ErrorMessage = "Bitte einen Kunden auswählen.";
            return;
        }

        if (type is null)
        {
            ErrorMessage = "Bitte eine Flaschenart auswählen.";
            return;
        }

        if (!TryParseQuantity(out var quantity) || quantity < 1)
        {
            ErrorMessage = "Die Anzahl muss eine ganze Zahl von mindestens 1 sein.";
            return;
        }

        if (Date is not { } date)
        {
            ErrorMessage = "Bitte ein Ausleihdatum wählen.";
            return;
        }

        var movement = new Movement
        {
            CustomerId = customer.Id,
            CylinderTypeId = type.Id,
            Kind = MovementKind.Issue,
            Quantity = quantity,
            Date = DateOnly.FromDateTime(date),
            Note = NullIfEmpty(Note),
            CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime,
        };

        var error = MovementValidator.Validate(_movements, movement);
        if (error is not null)
        {
            ErrorMessage = error;
            return;
        }

        try
        {
            await movementRepository.AddAsync(movement);
            HasChanges = true;
            _movements = await movementRepository.GetForCustomerAsync(customer.Id);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Die Ausleihe konnte nicht gespeichert werden: {ex.Message}";
            return;
        }

        if (closeAfter)
        {
            RequestClose();
            return;
        }

        // „Speichern und weitere erfassen“: Kunde und Datum bleiben, der Rest wird zurückgesetzt.
        ConfirmationMessage = $"Gespeichert: {quantity} × {type.Name}.";
        QuantityText = "1";
        Note = string.Empty;
        SelectedType = null;
        UpdateInfo();
    }
}
