using System.Windows;
using Gasflaschen.App.Services;
using Gasflaschen.App.ViewModels;
using Gasflaschen.Core.Text;
using Gasflaschen.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Gasflaschen.App;

public partial class App : Application
{
    private const string MutexName = @"Local\Gasflaschen.Verwaltung.SingleInstance";

    private Mutex? _mutex;
    private bool _ownsMutex;
    private ServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show($"Ein unerwarteter Fehler ist aufgetreten:\n\n{args.Exception.Message}",
                "Gasflaschen-Verwaltung", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        // Nur eine Programminstanz, damit nie zwei Prozesse gleichzeitig auf die Datenbank zugreifen.
        _mutex = new Mutex(initiallyOwned: true, MutexName, out _ownsMutex);
        if (!_ownsMutex)
        {
            MessageBox.Show("Die Gasflaschen-Verwaltung läuft bereits.", "Gasflaschen-Verwaltung",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        try
        {
            var services = new ServiceCollection();
            ConfigureServices(services);
            _services = services.BuildServiceProvider();

            await _services.GetRequiredService<DatabaseInitializer>().InitializeAsync();

            var viewModel = _services.GetRequiredService<MainViewModel>();
            var window = _services.GetRequiredService<MainWindow>();
            MainWindow = window;
            window.Show();
            await viewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Das Programm konnte nicht gestartet werden:\n\n{ex.Message}",
                "Gasflaschen-Verwaltung", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            // Sicherung beim Beenden (nur, wenn das Programm vollständig gestartet war).
            _services?.GetService<DatabaseBackupService>()?.CreateBackup();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Die Datensicherung ist fehlgeschlagen:\n\n{ex.Message}",
                "Gasflaschen-Verwaltung", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        _services?.Dispose();
        if (_ownsMutex)
            _mutex?.ReleaseMutex();
        _mutex?.Dispose();

        base.OnExit(e);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddGasflaschenData();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(new InvoiceTextGenerator());
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IClipboardService, ClipboardService>();

        services.AddSingleton<MainWindow>();
        services.AddSingleton<MainViewModel>();

        // Ansichten und Dialoge werden bei jedem Öffnen neu erzeugt.
        services.AddTransient<MovementsViewModel>();
        services.AddTransient<CustomersViewModel>();
        services.AddTransient<InvoiceTextViewModel>();
        services.AddTransient<CylinderTypesViewModel>();
        services.AddTransient<IssueDialogViewModel>();
        services.AddTransient<ReturnDialogViewModel>();
    }
}
