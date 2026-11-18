using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gasflaschen.App.Services;
using Gasflaschen.Core.Abstractions;
using Gasflaschen.Core.Models;

namespace Gasflaschen.App.ViewModels;

public partial class CylinderTypesViewModel(ICylinderTypeRepository repository, IDialogService dialogs) : ViewModelBase
{
    [ObservableProperty]
    private ObservableCollection<CylinderType> _cylinderTypes = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormTitle))]
    private CylinderType? _selectedType;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _name = string.Empty;

    public string FormTitle => SelectedType is null ? "Neue Flaschenart" : "Flaschenart bearbeiten";

    public override Task LoadAsync() => ReloadAsync(selectId: null);

    private async Task ReloadAsync(int? selectId)
    {
        var all = await repository.GetAllAsync();
        CylinderTypes = new ObservableCollection<CylinderType>(all);
        SelectedType = selectId is { } id ? CylinderTypes.FirstOrDefault(t => t.Id == id) : null;
    }

    partial void OnSelectedTypeChanged(CylinderType? value) => Name = value?.Name ?? string.Empty;

    [RelayCommand]
    private void NewType()
    {
        SelectedType = null;
        Name = string.Empty;
    }

    private bool CanSave() => !string.IsNullOrWhiteSpace(Name);

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        var name = Name.Trim();
        var currentId = SelectedType?.Id;

        if (CylinderTypes.Any(t => t.Id != currentId && string.Equals(t.Name, name, StringComparison.CurrentCultureIgnoreCase)))
        {
            dialogs.ShowError($"Die Flaschenart „{name}“ gibt es bereits.");
            return;
        }

        try
        {
            var type = new CylinderType { Id = currentId ?? 0, Name = name };

            if (currentId is null)
                await repository.AddAsync(type);
            else
                await repository.UpdateAsync(type);

            await ReloadAsync(type.Id);
        }
        catch (Exception ex)
        {
            dialogs.ShowError($"Die Flaschenart konnte nicht gespeichert werden.\n\n{ex.Message}");
        }
    }
}
