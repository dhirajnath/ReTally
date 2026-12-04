using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Companies;
using ReTally.Application.FinancialYears;
using ReTally.Domain.Auditing;
using ReTally.Domain.Common;
using ReTally.Infrastructure.Persistence;
using ReTally.Infrastructure.Tests.TestSupport;

namespace ReTally.Infrastructure.Tests.FinancialYears;

public class FinancialYearServiceTests
{
    [Fact]
    public async Task AddAsync_opens_the_next_year_and_makes_it_active()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var companyId = await CreateCompanyAsync(database);

        var years = await database.RunAsync(provider =>
            provider.GetRequiredService<IFinancialYearService>().AddAsync(
                companyId,
                new AddFinancialYearRequest
                {
                    StartDate = new DateOnly(2027, 4, 1),
                    EndDate = new DateOnly(2028, 3, 31),
                }));

        Assert.Equal(2, years.Count);
        var added = Assert.Single(years, year => year.IsActive);
        Assert.Equal("FY 2027-28", added.Name);
        Assert.All(years.Where(year => year.Id != added.Id), year => Assert.False(year.IsActive));

        var reloaded = await LoadYearsAsync(database, companyId);
        Assert.Equal(2, reloaded.Count);
        Assert.Single(reloaded, year => year.IsActive && year.Name == "FY 2027-28");

        var audits = await LoadAuditsAsync(database, companyId);
        var entry = Assert.Single(
            audits,
            audit => audit.Action == AuditAction.Created && audit.EntityName == "FinancialYear");
        Assert.Contains("FY 2027-28", entry.Details, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AddAsync_rejects_an_overlapping_period_and_stores_nothing()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var companyId = await CreateCompanyAsync(database);

        await Assert.ThrowsAsync<DomainException>(() =>
            database.RunAsync(provider =>
                provider.GetRequiredService<IFinancialYearService>().AddAsync(
                    companyId,
                    new AddFinancialYearRequest
                    {
                        StartDate = new DateOnly(2027, 1, 1),
                        EndDate = new DateOnly(2027, 12, 31),
                    })));

        var years = await LoadYearsAsync(database, companyId);
        Assert.Single(years);
        Assert.Equal("FY 2026-27", years[0].Name);
        Assert.True(years[0].IsActive);

        var audits = await LoadAuditsAsync(database, companyId);
        Assert.DoesNotContain(audits, audit => audit.EntityName == "FinancialYear");
    }

    [Fact]
    public async Task AddAsync_rejects_a_period_that_is_too_short()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var companyId = await CreateCompanyAsync(database);

        await Assert.ThrowsAsync<DomainException>(() =>
            database.RunAsync(provider =>
                provider.GetRequiredService<IFinancialYearService>().AddAsync(
                    companyId,
                    new AddFinancialYearRequest
                    {
                        StartDate = new DateOnly(2027, 4, 1),
                        EndDate = new DateOnly(2027, 4, 20),
                    })));

        Assert.Single(await LoadYearsAsync(database, companyId));
    }

    [Fact]
    public async Task SetActiveAsync_switches_the_open_period_and_survives_a_reload()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var companyId = await CreateCompanyAsync(database);

        var years = await database.RunAsync(provider =>
            provider.GetRequiredService<IFinancialYearService>().AddAsync(
                companyId,
                new AddFinancialYearRequest
                {
                    StartDate = new DateOnly(2027, 4, 1),
                    EndDate = new DateOnly(2028, 3, 31),
                }));

        var first = Assert.Single(years, year => year.Name == "FY 2026-27");

        var switched = await database.RunAsync(provider =>
            provider.GetRequiredService<IFinancialYearService>()
                .SetActiveAsync(companyId, first.Id));

        Assert.True(Assert.Single(switched, year => year.Id == first.Id).IsActive);
        Assert.Single(switched, year => year.IsActive);

        var reloaded = await LoadYearsAsync(database, companyId);
        Assert.True(Assert.Single(reloaded, year => year.Id == first.Id).IsActive);

        var audits = await LoadAuditsAsync(database, companyId);
        Assert.Contains(
            audits,
            audit => audit.Action == AuditAction.Updated &&
                     audit.Details.Contains("active period", StringComparison.Ordinal));
    }

    [Fact]
    public async Task CloseAsync_closes_a_previous_year_permanently()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var companyId = await CreateCompanyAsync(database);

        var years = await database.RunAsync(provider =>
            provider.GetRequiredService<IFinancialYearService>().AddAsync(
                companyId,
                new AddFinancialYearRequest
                {
                    StartDate = new DateOnly(2027, 4, 1),
                    EndDate = new DateOnly(2028, 3, 31),
                }));

        var first = Assert.Single(years, year => year.Name == "FY 2026-27");
        var second = Assert.Single(years, year => year.Name == "FY 2027-28");

        var closed = await database.RunAsync(provider =>
            provider.GetRequiredService<IFinancialYearService>().CloseAsync(companyId, first.Id));

        var closedYear = Assert.Single(closed, year => year.Id == first.Id);
        Assert.True(closedYear.IsClosed);
        Assert.NotNull(closedYear.ClosedUtc);
        Assert.True(Assert.Single(closed, year => year.Id == second.Id).IsActive);

        var reloaded = await LoadYearsAsync(database, companyId);
        Assert.True(Assert.Single(reloaded, year => year.Id == first.Id).IsClosed);

        await Assert.ThrowsAsync<DomainException>(() =>
            database.RunAsync(provider =>
                provider.GetRequiredService<IFinancialYearService>()
                    .SetActiveAsync(companyId, first.Id)));

        var audits = await LoadAuditsAsync(database, companyId);
        Assert.Contains(audits, audit => audit.Action == AuditAction.Closed);
    }

    [Fact]
    public async Task CloseAsync_refuses_to_close_the_active_year()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var companyId = await CreateCompanyAsync(database);

        var years = await LoadYearsAsync(database, companyId);
        var active = Assert.Single(years);

        await Assert.ThrowsAsync<DomainException>(() =>
            database.RunAsync(provider =>
                provider.GetRequiredService<IFinancialYearService>()
                    .CloseAsync(companyId, active.Id)));

        Assert.False(Assert.Single(await LoadYearsAsync(database, companyId)).IsClosed);
    }

    [Fact]
    public async Task ListAsync_returns_years_in_date_order()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var companyId = await CreateCompanyAsync(database);

        await database.RunAsync(provider =>
            provider.GetRequiredService<IFinancialYearService>().AddAsync(
                companyId,
                new AddFinancialYearRequest
                {
                    StartDate = new DateOnly(2027, 4, 1),
                    EndDate = new DateOnly(2028, 3, 31),
                }));

        var years = await LoadYearsAsync(database, companyId);

        Assert.Collection(
            years,
            first => Assert.Equal(new DateOnly(2026, 4, 1), first.StartDate),
            second => Assert.Equal(new DateOnly(2027, 4, 1), second.StartDate));
    }

    [Fact]
    public async Task Service_rejects_an_unknown_company()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        await Assert.ThrowsAsync<DomainException>(() =>
            database.RunAsync(provider =>
                provider.GetRequiredService<IFinancialYearService>().ListAsync(Guid.CreateVersion7())));
    }

    private static Task<Guid> CreateCompanyAsync(SqliteTestDatabase database) =>
        database.RunAsync(async provider =>
        {
            var created = await provider.GetRequiredService<ICompanyService>().CreateAsync(
                new CreateCompanyRequest
                {
                    Name = "Acme Traders",
                    BooksBeginDate = new DateOnly(2026, 4, 1),
                });

            return created.Id;
        });

    private static Task<IReadOnlyList<FinancialYearListItem>> LoadYearsAsync(
        SqliteTestDatabase database,
        Guid companyId) =>
        database.RunAsync(provider =>
            provider.GetRequiredService<IFinancialYearService>().ListAsync(companyId));

    private static Task<List<AuditEntry>> LoadAuditsAsync(SqliteTestDatabase database, Guid companyId) =>
        database.RunAsync(provider =>
            provider.GetRequiredService<ReTallyDbContext>()
                .AuditEntries
                .AsNoTracking()
                .Where(entry => entry.CompanyId == companyId)
                .ToListAsync());
}
