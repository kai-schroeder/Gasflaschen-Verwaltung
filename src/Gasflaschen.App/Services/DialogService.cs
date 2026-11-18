using System.Windows;
using Gasflaschen.App.ViewModels;
using Gasflaschen.App.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Gasflaschen.App.Services;

public sealed class DialogService(IServiceProvider services) : IDialogService
{
    private const string Title = "Gasflaschen-Verwaltung";

    public void ShowError(string message) =>
        MessageBox.Show(message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public bool Confirm(string message, string title) =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public async Task<bool> ShowIssueDialogAsync(int? customerId)
    {
        var viewModel = services.GetRequiredService<IssueDialogViewModel>();
        await viewModel.InitializeAsync(customerId);
        return Show(viewModel);
    }

    public async Task<bool> ShowReturnDialogAsync(int? customerId)
    {
        var viewModel = services.GetRequiredService<ReturnDialogViewModel>();
        await viewModel.InitializeAsync(customerId);
        return Show(viewModel);
    }

    private static bool Show(DialogViewModelBase viewModel)
    {
        var window = new DialogWindow
        {
            Owner = Application.Current.MainWindow,
            DataContext = viewModel,
        };
        viewModel.CloseRequested += window.Close;
        window.ShowDialog();
        viewModel.CloseRequested -= window.Close;
        return viewModel.HasChanges;
    }
}
