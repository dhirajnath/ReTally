using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Accounting;
using ReTally.Application.Common;
using ReTally.Application.Companies;
using ReTally.Application.FinancialYears;
using ReTally.Application.Reports;
using ReTally.Application.Vouchers;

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
        services.AddScoped<IVoucherService, VoucherService>();
        services.AddScoped<ITrialBalanceService, TrialBalanceService>();
        return services;
    }
}
