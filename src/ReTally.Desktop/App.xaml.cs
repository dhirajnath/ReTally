using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReTally.Application.Abstractions;
using ApplicationRegistration = ReTally.Application.ServiceCollectionExtensions;
using ReTally.Desktop.Services;
using ReTally.Desktop.ViewModels;
using ReTally.Desktop.Views;
using ReTally.Infrastructure;
using ReTally.Infrastructure.Persistence;

namespace ReTally.Desktop;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            _services = BuildServices();
            InitializeDatabase(_services);

            var window = _services.GetRequiredService<MainWindow>();
            MainWindow = window;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            window.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"ReTally could not start.{Environment.NewLine}{Environment.NewLine}{ex.Message}",
                "ReTally startup error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    private static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));

        var databasePath = SqliteDatabaseLocation.ResolveDefault();

        ApplicationRegistration.AddReTallyApplication(services);
        services.AddReTallyInfrastructure(databasePath);

        services.AddSingleton<ScopedExecutor>();
        services.AddSingleton<ICompanyDialogService, CompanyDialogService>();
        services.AddSingleton<IFinancialYearDialogService, FinancialYearDialogService>();
        services.AddSingleton<IAccountingDialogService, AccountingDialogService>();
        services.AddSingleton<IBackupDialogService, BackupDialogService>();

        services.AddSingleton(provider => new MainWindowViewModel(
            provider.GetRequiredService<ScopedExecutor>(),
            provider.GetRequiredService<ICompanyDialogService>(),
            provider.GetRequiredService<IFinancialYearDialogService>(),
            provider.GetRequiredService<IAccountingDialogService>(),
            provider.GetRequiredService<IBackupDialogService>(),
            databasePath));

        services.AddSingleton<MainWindow>();
        services.AddTransient<CreateCompanyViewModel>();
        services.AddTransient<CreateCompanyWindow>();
        services.AddTransient<AddFinancialYearViewModel>();
        services.AddTransient<AddFinancialYearWindow>();
        services.AddTransient<CreateAccountGroupViewModel>();
        services.AddTransient<CreateAccountGroupWindow>();
        services.AddTransient<CreateLedgerViewModel>();
        services.AddTransient<CreateLedgerWindow>();
        services.AddTransient<CreateVoucherViewModel>();
        services.AddTransient<CreateVoucherWindow>();

        return services.BuildServiceProvider();
    }

    private static void InitializeDatabase(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider
            .GetRequiredService<IDatabaseInitializer>()
            .InitializeAsync()
            .GetAwaiter()
            .GetResult();
    }
}
