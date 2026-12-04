using Microsoft.Extensions.DependencyInjection;
using ReTally.Desktop.Views;

namespace ReTally.Desktop.Services;

public interface IAccountingDialogService
{
    Task<bool> ShowCreateGroupAsync(Guid companyId);

    Task<bool> ShowCreateLedgerAsync(Guid companyId);

    Task<bool> ShowCreateVoucherAsync(Guid companyId);
}

internal sealed class AccountingDialogService : IAccountingDialogService
{
    private readonly IServiceProvider _services;

    public AccountingDialogService(IServiceProvider services)
    {
        _services = services;
    }

    public async Task<bool> ShowCreateGroupAsync(Guid companyId)
    {
        var window = _services.GetRequiredService<CreateAccountGroupWindow>();
        window.Owner = System.Windows.Application.Current?.MainWindow;
        await window.PrepareAsync(companyId);
        return window.ShowDialog() == true;
    }

    public async Task<bool> ShowCreateLedgerAsync(Guid companyId)
    {
        var window = _services.GetRequiredService<CreateLedgerWindow>();
        window.Owner = System.Windows.Application.Current?.MainWindow;
        await window.PrepareAsync(companyId);
        return window.ShowDialog() == true;
    }

    public async Task<bool> ShowCreateVoucherAsync(Guid companyId)
    {
        var window = _services.GetRequiredService<CreateVoucherWindow>();
        window.Owner = System.Windows.Application.Current?.MainWindow;
        await window.PrepareAsync(companyId);
        return window.ShowDialog() == true;
    }
}
