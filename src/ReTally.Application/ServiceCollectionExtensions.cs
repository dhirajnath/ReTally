using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Accounting;
using ReTally.Application.Common;
using ReTally.Application.Companies;
using ReTally.Application.FinancialYears;

namespace ReTally.Application;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddReTallyApplication(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ICurrentUser, WindowsCurrentUser>();
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<IFinancialYearService, FinancialYearService>();
        services.AddScoped<IAccountingService, AccountingService>();
        return services;
    }
}
