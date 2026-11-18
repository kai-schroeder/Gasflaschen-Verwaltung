using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gasflaschen.App.Services;
using Gasflaschen.Core.Abstractions;
using Gasflaschen.Core.Models;
using Gasflaschen.Core.Text;

namespace Gasflaschen.App.ViewModels;

public partial class InvoiceTextViewModel(
    ICustomerRepository customerRepository,
    ICylinderTypeRepository typeRepository,
    IMovementRepository movementRepository,
    InvoiceTextGenerator generator,
    IClipboardService clipboard,
    IDialogService dialogs,
    TimeProvider timeProvider) : ViewModelBase
{
    [ObservableProperty]
    private IReadOnlyList<Customer> _customers = [];

    [ObservableProperty]
    private Customer? _selectedCustomer;

    [ObservableProperty]
    private DateTime? _fromDate;

    [ObservableProperty]
    private DateTime? _toDate;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CopyTextCommand))]
    private string _resultText = string.Empty;

    [ObservableProperty]
    private string _totalRentalDaysText = string.Empty;

    [ObservableProperty]
    private string _hint = string.Empty;

    public override async Task LoadAsync() => Customers = await customerRepository.GetAllAsync();

    partial void OnSelectedCustomerChanged(Customer? value) => _ = GenerateSafeAsync();

    partial void OnFromDateChanged(DateTime? value) => _ = GenerateSafeAsync();

    partial void OnToDateChanged(DateTime? value) => _ = GenerateSafeAsync();

    [RelayCommand]
    private Task RefreshAsync() => GenerateSafeAsync();

    private async Task GenerateSafeAsync()
    {
        try
        {
            await GenerateAsync();
        }
        catch (Exception ex)
        {
            dialogs.ShowError($"Der Rechnungstext konnte nicht erstellt werden.\n\n{ex.Message}");
        }
    }

    private async Task GenerateAsync()
    {
        Hint = string.Empty;

        if (SelectedCustomer is not { } customer)
        {
            ResultText = string.Empty;
            TotalRentalDaysText = string.Empty;
            return;
        }

        if (FromDate is { } fromDate && ToDate is { } toDate && fromDate > toDate)
        {
            ResultText = string.Empty;
            TotalRentalDaysText = string.Empty;
            Hint = "Das Startdatum liegt nach dem Enddatum.";
            return;
        }

        var movements = await movementRepository.GetForCustomerAsync(customer.Id);
        var types = await typeRepository.GetAllAsync();

        // Eingaben können sich während des Ladens geändert haben – dann liefert ein neuer Durchlauf das Ergebnis.
        if (SelectedCustomer?.Id != customer.Id)
            return;

        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var result = generator.Build(movements, types, today, ToDateOnly(FromDate), ToDateOnly(ToDate));

        ResultText = generator.Format(result);
        TotalRentalDaysText = result.TotalRentalDays.ToString();
    }

    private static DateOnly? ToDateOnly(DateTime? value) => value is { } v ? DateOnly.FromDateTime(v) : null;

    private bool CanCopy() => !string.IsNullOrWhiteSpace(ResultText);

    [RelayCommand(CanExecute = nameof(CanCopy))]
    private void CopyText()
    {
        try
        {
            clipboard.SetText(ResultText);
            Hint = "In die Zwischenablage kopiert.";
        }
        catch (Exception ex)
        {
            dialogs.ShowError($"Der Text konnte nicht kopiert werden.\n\n{ex.Message}");
        }
    }
}
