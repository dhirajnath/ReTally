using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Abstractions;
using ReTally.Application.Common;
using ReTally.Application.Companies;
using ReTally.Domain.Auditing;
using ReTally.Domain.Common;
using ReTally.Domain.Companies;
using ReTally.Infrastructure.Persistence;
using ReTally.Infrastructure.Tests.TestSupport;

namespace ReTally.Infrastructure.Tests.Companies;

public class CompanyPersistenceTests
{
    private static CreateCompanyRequest Request(string name = "Acme Traders") => new()
    {
        Name = name,
        MailingName = "Acme",
        AddressLine1 = "12 Market Road",
        City = "Pune",
        State = "Maharashtra",
        Pincode = "411001",
        Country = "India",
        BooksBeginDate = new DateOnly(2026, 4, 1),
    };

    [Fact]
    public async Task CreateCompany_persists_the_company_and_its_first_financial_year()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        var created = await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().CreateAsync(Request()));

        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal("Acme Traders", created.Name);
        Assert.Equal("FY 2026-27", created.ActiveFinancialYearName);
        Assert.Equal(new DateOnly(2027, 3, 31), created.FinancialYearEnd);

        var reloaded = await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().GetAsync(created.Id));

        Assert.NotNull(reloaded);
        Assert.Equal("Acme Traders", reloaded!.Name);
        Assert.Equal(1, reloaded.FinancialYearCount);
        Assert.Equal(new DateOnly(2026, 4, 1), reloaded.BooksBeginDate);
        Assert.Equal("INR", reloaded.BaseCurrencyCode);
    }

    [Fact]
    public async Task CreateCompany_writes_an_audit_entry_in_the_same_transaction()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        var created = await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().CreateAsync(Request()));

        var entries = await database.RunAsync(provider =>
            provider.GetRequiredService<ReTallyDbContext>()
                .AuditEntries
                .AsNoTracking()
                .ToListAsync());

        var entry = Assert.Single(entries);
        Assert.Equal("Company", entry.EntityName);
        Assert.Equal(created.Id, entry.EntityId);
        Assert.Equal(created.Id, entry.CompanyId);
        Assert.Equal(AuditAction.Created, entry.Action);
        Assert.Contains("Acme Traders", entry.Details, StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace(entry.UserName));
    }

    [Fact]
    public async Task CreateCompany_rejects_a_duplicate_name_ignoring_case()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().CreateAsync(Request("Acme Traders")));

        await Assert.ThrowsAsync<DuplicateCompanyNameException>(() =>
            database.RunAsync(provider =>
                provider.GetRequiredService<ICompanyService>().CreateAsync(Request("acme traders"))));

        var companies = await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().ListAsync());

        Assert.Single(companies);
    }

    [Fact]
    public async Task CreateCompany_with_invalid_domain_data_stores_nothing()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        await Assert.ThrowsAsync<DomainException>(() =>
            database.RunAsync(provider =>
                provider.GetRequiredService<ICompanyService>()
                    .CreateAsync(Request() with { Gstin = "NOT-A-GSTIN" })));

        var companies = await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().ListAsync());

        Assert.Empty(companies);
    }

    [Fact]
    public async Task UnitOfWork_rolls_back_every_change_when_saving_fails()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var now = DateTime.UtcNow;
        var details = new CompanyDetails
        {
            Name = "Duplicate Co",
            BooksBeginDate = new DateOnly(2026, 4, 1),
        };

        await Assert.ThrowsAsync<UniqueConstraintViolationException>(() =>
            database.RunAsync(provider =>
            {
                var repository = provider.GetRequiredService<ICompanyRepository>();
                var unitOfWork = provider.GetRequiredService<IUnitOfWork>();

                return unitOfWork.ExecuteAsync<bool>(_ =>
                {
                    repository.Add(Company.Create(details, now));
                    repository.Add(Company.Create(details, now));
                    return Task.FromResult(true);
                });
            }));

        var companyCount = await database.RunAsync(provider =>
            provider.GetRequiredService<ReTallyDbContext>().Companies.CountAsync());
        var auditCount = await database.RunAsync(provider =>
            provider.GetRequiredService<ReTallyDbContext>().AuditEntries.CountAsync());

        Assert.Equal(0, companyCount);
        Assert.Equal(0, auditCount);
    }

    [Fact]
    public async Task A_new_financial_year_round_trips_with_the_company()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        var created = await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().CreateAsync(Request()));

        var addedYearId = await database.RunAsync(provider =>
        {
            var repository = provider.GetRequiredService<ICompanyRepository>();
            var unitOfWork = provider.GetRequiredService<IUnitOfWork>();

            return unitOfWork.ExecuteAsync(async cancellationToken =>
            {
                var company = await repository.GetByIdAsync(created.Id, cancellationToken);
                Assert.NotNull(company);

                var year = company!.AddFinancialYear(
                    new DateOnly(2027, 4, 1),
                    new DateOnly(2028, 3, 31),
                    null,
                    DateTime.UtcNow);

                repository.AddFinancialYear(year);
                return year.Id;
            });
        });

        var reloaded = await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().GetAsync(created.Id));

        Assert.NotNull(reloaded);
        Assert.Equal(2, reloaded!.FinancialYearCount);
        Assert.Equal("FY 2027-28", reloaded.ActiveFinancialYearName);
        Assert.NotEqual(Guid.Empty, addedYearId);
    }

    [Fact]
    public async Task ListAsync_returns_companies_ordered_by_name()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().CreateAsync(Request("Zenith Exports")));
        await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().CreateAsync(Request("Anand Traders")));

        var companies = await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().ListAsync());

        Assert.Collection(
            companies,
            first => Assert.Equal("Anand Traders", first.Name),
            second => Assert.Equal("Zenith Exports", second.Name));
    }
}
