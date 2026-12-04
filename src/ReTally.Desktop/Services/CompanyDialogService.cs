using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Companies;
using ReTally.Desktop.Views;

namespace ReTally.Desktop.Services;

public interface ICompanyDialogService
{
    Task<CompanyListItem?> ShowCreateCompanyAsync();
}

internal sealed class CompanyDialogService : ICompanyDialogService
{
    private readonly IServiceProvider _services;

    public CompanyDialogService(IServiceProvider services)
    {
        _services = services;
    }

    public Task<CompanyListItem?> ShowCreateCompanyAsync()
    {
        var window = _services.GetRequiredService<CreateCompanyWindow>();
        window.Owner = System.Windows.Application.Current?.MainWindow;
        var accepted = window.ShowDialog() == true;
        return Task.FromResult(accepted ? window.CreatedCompany : null);
    }
}
