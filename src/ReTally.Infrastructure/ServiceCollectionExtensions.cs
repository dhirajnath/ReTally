using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Abstractions;
using ReTally.Infrastructure.Persistence;
using ReTally.Infrastructure.Repositories;
using ReTally.Infrastructure.Services;

namespace ReTally.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddReTallyInfrastructure(
        this IServiceCollection services,
        string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        var fullPath = Path.GetFullPath(databasePath);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            ForeignKeys = true,
            Pooling = true,
        }.ToString();

        services.AddDbContext<ReTallyDbContext>(options => options.UseSqlite(connectionString));

        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IAccountingRepository, AccountingRepository>();
        services.AddScoped<IVoucherRepository, VoucherRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.AddScoped<IDatabaseInitializer, SqliteDatabaseInitializer>();
        services.AddScoped<IDatabaseBackupService, SqliteBackupService>();

        return services;
    }
}
