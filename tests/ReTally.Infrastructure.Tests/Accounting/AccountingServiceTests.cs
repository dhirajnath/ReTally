using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Abstractions;
using ReTally.Application.Accounting;
using ReTally.Application.Companies;
using ReTally.Application.FinancialYears;
using ReTally.Domain.Accounting;
using ReTally.Domain.Common;
using ReTally.Infrastructure.Persistence;
using ReTally.Infrastructure.Tests.TestSupport;

namespace ReTally.Infrastructure.Tests.Accounting;

public class AccountingServiceTests
{
    private static CreateCompanyRequest CompanyRequest(string name = "Acme Traders") => new()
    {
        Name = name,
        BooksBeginDate = new DateOnly(2026, 4, 1),
    };

    private static CreateAccountGroupRequest GroupRequest(
        Guid companyId,
        string name,
        Guid? parentGroupId = null,
        AccountClassification? classification = AccountClassification.Asset) => new(
            companyId,
            name,
            parentGroupId,
            classification);

    private static CreateLedgerRequest LedgerRequest(
        Guid companyId,
        Guid groupId,
        string name,
        decimal openingBalance = 0m,
        BalanceType balanceType = BalanceType.Debit,
        Guid financialYearId = default) => new()
        {
            CompanyId = companyId,
            FinancialYearId = financialYearId,
            Name = name,
            AccountGroupId = groupId,
            OpeningBalance = openingBalance,
            OpeningBalanceType = balanceType,
            IsBillWise = true,
            MaintainCostCentres = true,
            DefaultCostCentre = "Head Office",
        };

    private static Task<CompanyListItem> CreateCompanyAsync(SqliteTestDatabase database, string name = "Acme Traders")
        => database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().CreateAsync(CompanyRequest(name)));

    [Fact]
    public async Task Groups_form_a_hierarchy_and_sub_groups_inherit_the_classification()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var company = await CreateCompanyAsync(database);

        var assets = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateGroupAsync(GroupRequest(company.Id, "Assets")));

        await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateGroupAsync(GroupRequest(company.Id, "Cash & Bank", assets.Id, null)));

        var groups = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().ListGroupsAsync(company.Id));

        Assert.Equal(2, groups.Count);
        var cash = Assert.Single(groups, group => group.Name == "Cash & Bank");
        Assert.Equal(assets.Id, cash.ParentGroupId);
        Assert.Equal("Assets", cash.ParentName);
        Assert.Equal("Assets / Cash & Bank", cash.HierarchyPath);
        Assert.Equal("Asset", cash.ClassificationDisplay);

        var auditEntries = await database.RunAsync(provider =>
            provider.GetRequiredService<ReTallyDbContext>()
                .AuditEntries
                .Where(entry => entry.EntityName == "AccountGroup")
                .ToListAsync());

        Assert.Equal(2, auditEntries.Count);
        Assert.All(auditEntries, entry => Assert.Equal(company.Id, entry.CompanyId));
    }

    [Fact]
    public async Task Duplicate_group_names_are_rejected_ignoring_case()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var company = await CreateCompanyAsync(database);

        await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateGroupAsync(GroupRequest(company.Id, "Current Assets")));

        await Assert.ThrowsAsync<DomainException>(() => database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateGroupAsync(GroupRequest(company.Id, "current assets"))));

        var groups = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().ListGroupsAsync(company.Id));

        Assert.Single(groups);
    }

    [Fact]
    public async Task Group_names_are_scoped_to_their_company()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var first = await CreateCompanyAsync(database, "Acme Traders");
        var second = await CreateCompanyAsync(database, "Zenith Exports");

        await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateGroupAsync(GroupRequest(first.Id, "Assets", classification: AccountClassification.Asset)));

        await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateGroupAsync(GroupRequest(second.Id, "Assets", classification: AccountClassification.Liability)));

        var firstGroups = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().ListGroupsAsync(first.Id));
        var secondGroups = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().ListGroupsAsync(second.Id));

        Assert.Single(firstGroups);
        Assert.Equal("Asset", Assert.Single(firstGroups).ClassificationDisplay);
        Assert.Equal("Liability", Assert.Single(secondGroups).ClassificationDisplay);
    }

    [Fact]
    public async Task A_ledger_stores_its_opening_balance_for_the_active_year()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var company = await CreateCompanyAsync(database);

        var group = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateGroupAsync(GroupRequest(company.Id, "Bank Accounts")));

        await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().CreateLedgerAsync(
                LedgerRequest(company.Id, group.Id, "HDFC Current", 1250.50m, BalanceType.Credit)));

        var ledgers = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .ListLedgersAsync(company.Id, Guid.Empty));

        var ledger = Assert.Single(ledgers);
        Assert.Equal("HDFC Current", ledger.Name);
        Assert.Equal("Bank Accounts", ledger.GroupName);
        Assert.Equal("Asset", ledger.ClassificationDisplay);
        Assert.Equal(1250.50m, ledger.OpeningBalance);
        Assert.Equal("1,250.50 Cr", ledger.OpeningBalanceDisplay);
        Assert.Equal("FY 2026-27", ledger.FinancialYearName);
        Assert.True(ledger.IsBillWise);
        Assert.Equal("Head Office", ledger.CostCentreDisplay);

        var stored = await database.RunAsync(provider =>
            provider.GetRequiredService<ReTallyDbContext>()
                .LedgerOpeningBalances
                .AsNoTracking()
                .SingleAsync());

        Assert.Equal(1250.50m, stored.Amount);
        Assert.Equal(BalanceType.Credit, stored.BalanceType);
        Assert.Equal(company.Id, stored.CompanyId);
    }

    [Fact]
    public async Task A_ledger_cannot_use_a_group_from_another_company()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var first = await CreateCompanyAsync(database, "Acme Traders");
        var second = await CreateCompanyAsync(database, "Zenith Exports");

        var foreignGroup = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateGroupAsync(GroupRequest(second.Id, "Assets")));

        await Assert.ThrowsAsync<DomainException>(() => database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateLedgerAsync(LedgerRequest(first.Id, foreignGroup.Id, "Cash"))));

        var ledgers = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().ListLedgersAsync(first.Id, Guid.Empty));

        Assert.Empty(ledgers);
    }

    [Fact]
    public async Task A_ledger_cannot_be_opened_in_a_closed_financial_year()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var company = await CreateCompanyAsync(database);

        var group = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateGroupAsync(GroupRequest(company.Id, "Assets")));

        // Add a following year (it becomes active) so the first year can be closed.
        await database.RunAsync(provider =>
            provider.GetRequiredService<IFinancialYearService>().AddAsync(
                company.Id,
                new AddFinancialYearRequest
                {
                    StartDate = new DateOnly(2027, 4, 1),
                    EndDate = new DateOnly(2028, 3, 31),
                }));

        var years = await database.RunAsync(provider =>
            provider.GetRequiredService<IFinancialYearService>().ListAsync(company.Id));
        var firstYear = Assert.Single(years, year => year.StartDate == new DateOnly(2026, 4, 1));

        await database.RunAsync(provider =>
            provider.GetRequiredService<IFinancialYearService>()
                .CloseAsync(company.Id, firstYear.Id));

        var exception = await Assert.ThrowsAsync<DomainException>(() => database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().CreateLedgerAsync(
                LedgerRequest(company.Id, group.Id, "Cash", financialYearId: firstYear.Id))));

        Assert.Contains("closed", exception.Message, StringComparison.OrdinalIgnoreCase);

        var ledgers = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .ListLedgersAsync(company.Id, firstYear.Id));

        Assert.Empty(ledgers);
    }

    [Fact]
    public async Task Duplicate_ledger_names_are_rejected()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var company = await CreateCompanyAsync(database);

        var group = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateGroupAsync(GroupRequest(company.Id, "Assets")));

        await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateLedgerAsync(LedgerRequest(company.Id, group.Id, "Cash")));

        await Assert.ThrowsAsync<DomainException>(() => database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateLedgerAsync(LedgerRequest(company.Id, group.Id, "CASH"))));
    }

    [Fact]
    public async Task Groups_and_ledgers_survive_an_application_restart()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var company = await CreateCompanyAsync(database);

        var group = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>()
                .CreateGroupAsync(GroupRequest(company.Id, "Assets")));

        await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().CreateLedgerAsync(
                LedgerRequest(company.Id, group.Id, "Cash", 500m, BalanceType.Debit)));

        await database.RestartAsync();

        var groups = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().ListGroupsAsync(company.Id));
        var ledgers = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().ListLedgersAsync(company.Id, Guid.Empty));

        Assert.Single(groups);
        var ledger = Assert.Single(ledgers);
        Assert.Equal("Cash", ledger.Name);
        Assert.Equal("500.00 Dr", ledger.OpeningBalanceDisplay);
        Assert.Equal("FY 2026-27", ledger.FinancialYearName);
    }
}
