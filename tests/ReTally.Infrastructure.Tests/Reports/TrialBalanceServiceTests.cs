using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Accounting;
using ReTally.Application.Companies;
using ReTally.Application.Reports;
using ReTally.Application.Vouchers;
using ReTally.Domain.Accounting;
using ReTally.Domain.Vouchers;
using ReTally.Infrastructure.Tests.TestSupport;

namespace ReTally.Infrastructure.Tests.Reports;

public class TrialBalanceServiceTests
{
    private sealed record Books(
        CompanyListItem Company,
        LedgerListItem Cash,
        LedgerListItem Sales,
        LedgerListItem Capital);

    private static async Task<Books> OpenBooksAsync(SqliteTestDatabase database)
    {
        var company = await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().CreateAsync(new CreateCompanyRequest
            {
                Name = "Acme Traders",
                BooksBeginDate = new DateOnly(2026, 4, 1),
            }));

        var assets = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().CreateGroupAsync(
                new CreateAccountGroupRequest(company.Id, "Assets", null, AccountClassification.Asset)));

        var income = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().CreateGroupAsync(
                new CreateAccountGroupRequest(company.Id, "Income", null, AccountClassification.Income)));

        var equity = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().CreateGroupAsync(
                new CreateAccountGroupRequest(company.Id, "Equity", null, AccountClassification.Equity)));

        async Task<LedgerListItem> CreateLedgerAsync(
            Guid groupId,
            string name,
            decimal opening,
            BalanceType side)
            => await database.RunAsync(provider =>
                provider.GetRequiredService<IAccountingService>().CreateLedgerAsync(new CreateLedgerRequest
                {
                    CompanyId = company.Id,
                    Name = name,
                    AccountGroupId = groupId,
                    OpeningBalance = opening,
                    OpeningBalanceType = side,
                }));

        var cash = await CreateLedgerAsync(assets.Id, "Cash", 1000m, BalanceType.Debit);
        var sales = await CreateLedgerAsync(income.Id, "Sales", 0m, BalanceType.Credit);
        var capital = await CreateLedgerAsync(equity.Id, "Capital", 1000m, BalanceType.Credit);

        return new Books(company, cash, sales, capital);
    }

    [Fact]
    public async Task The_trial_balance_adds_openings_and_posted_vouchers()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var books = await OpenBooksAsync(database);

        await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().CreateAsync(new CreateVoucherRequest
            {
                CompanyId = books.Company.Id,
                VoucherType = VoucherType.Receipt,
                Date = new DateOnly(2026, 5, 1),
                Narration = "Cash sale",
                Lines =
                [
                    new VoucherLineRequest(books.Cash.Id, 500m, 0m),
                    new VoucherLineRequest(books.Sales.Id, 0m, 500m),
                ],
            }));

        var report = await database.RunAsync(provider =>
            provider.GetRequiredService<ITrialBalanceService>().GetAsync(books.Company.Id));

        Assert.True(report.IsBalanced);
        Assert.Equal("FY 2026-27", report.FinancialYearName);
        Assert.Equal(3, report.Rows.Count);
        Assert.Equal(1500m, report.TotalClosingDebit);
        Assert.Equal(1500m, report.TotalClosingCredit);
        Assert.Equal(500m, report.TotalPeriodDebit);
        Assert.Equal(500m, report.TotalPeriodCredit);
        Assert.Equal(1000m, report.TotalOpeningDebit);
        Assert.Equal(1000m, report.TotalOpeningCredit);

        var cash = Assert.Single(report.Rows, row => row.LedgerName == "Cash");
        Assert.Equal(1000m, cash.OpeningDebit);
        Assert.Equal(500m, cash.PeriodDebit);
        Assert.Equal(1500m, cash.ClosingDebit);

        var sales = Assert.Single(report.Rows, row => row.LedgerName == "Sales");
        Assert.Equal(500m, sales.PeriodCredit);
        Assert.Equal(500m, sales.ClosingCredit);
        Assert.Equal("Assets", cash.GroupPath);
        Assert.Equal("Income", sales.GroupPath);
    }

    [Fact]
    public async Task A_credit_opening_balance_reduces_the_closing_position()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var books = await OpenBooksAsync(database);

        await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().CreateAsync(new CreateVoucherRequest
            {
                CompanyId = books.Company.Id,
                VoucherType = VoucherType.Payment,
                Date = new DateOnly(2026, 5, 2),
                Lines =
                [
                    new VoucherLineRequest(books.Capital.Id, 250m, 0m),
                    new VoucherLineRequest(books.Cash.Id, 0m, 250m),
                ],
            }));

        var report = await database.RunAsync(provider =>
            provider.GetRequiredService<ITrialBalanceService>().GetAsync(books.Company.Id));

        Assert.True(report.IsBalanced);

        var cash = Assert.Single(report.Rows, row => row.LedgerName == "Cash");
        Assert.Equal(750m, cash.ClosingDebit);
        Assert.Equal(0m, cash.ClosingCredit);

        var capital = Assert.Single(report.Rows, row => row.LedgerName == "Capital");
        Assert.Equal(750m, capital.ClosingCredit);
        Assert.Equal(250m, capital.PeriodDebit);
    }

    [Fact]
    public async Task An_empty_year_still_shows_the_opening_balances()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var books = await OpenBooksAsync(database);

        var report = await database.RunAsync(provider =>
            provider.GetRequiredService<ITrialBalanceService>().GetAsync(books.Company.Id));

        Assert.True(report.IsBalanced);
        Assert.Equal(2, report.Rows.Count(row => row.OpeningDebit > 0 || row.OpeningCredit > 0));
        Assert.Equal(0m, report.TotalPeriodDebit);
        Assert.Equal(0m, report.TotalPeriodCredit);
    }
}
