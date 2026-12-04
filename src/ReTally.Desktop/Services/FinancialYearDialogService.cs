using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Desktop.Views;

namespace ReTally.Desktop.Services;

public interface IFinancialYearDialogService
{
    /// <summary>Shows the open-year dialog. Returns true when a year was created.</summary>
    Task<bool> ShowAddFinancialYearAsync(Guid companyId, DateOnly suggestedStart);

    /// <summary>Asks the user to confirm an action that cannot be undone.</summary>
    bool Confirm(string message, string title);
}

internal sealed class FinancialYearDialogService : IFinancialYearDialogService
{
    private readonly IServiceProvider _services;

    public FinancialYearDialogService(IServiceProvider services)
    {
        _services = services;
    }

    public Task<bool> ShowAddFinancialYearAsync(Guid companyId, DateOnly suggestedStart)
    {
        var window = _services.GetRequiredService<AddFinancialYearWindow>();
        window.Owner = System.Windows.Application.Current?.MainWindow;
        window.Configure(companyId, suggestedStart);

        var accepted = window.ShowDialog() == true;
        return Task.FromResult(accepted);
    }

    public bool Confirm(string message, string title)
    {
        var owner = System.Windows.Application.Current?.MainWindow;

        var result = owner is null
            ? MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question)
            : MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);

        return result == MessageBoxResult.Yes;
    }
}
