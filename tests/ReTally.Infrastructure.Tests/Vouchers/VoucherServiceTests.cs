using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Accounting;
using ReTally.Application.Companies;
using ReTally.Application.FinancialYears;
using ReTally.Application.Vouchers;
using ReTally.Domain.Accounting;
using ReTally.Domain.Common;
using ReTally.Domain.Vouchers;
using ReTally.Infrastructure.Persistence;
using ReTally.Infrastructure.Tests.TestSupport;

namespace ReTally.Infrastructure.Tests.Vouchers;

public class VoucherServiceTests
{
    private sealed record Books(
        CompanyListItem Company,
        LedgerListItem Cash,
        LedgerListItem Sales,
        LedgerListItem Bank);

    private static async Task<Books> OpenBooksAsync(
        SqliteTestDatabase database,
        string companyName = "Acme Traders")
    {
        var company = await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().CreateAsync(new CreateCompanyRequest
            {
                Name = companyName,
                BooksBeginDate = new DateOnly(2026, 4, 1),
            }));

        var assets = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().CreateGroupAsync(
                new CreateAccountGroupRequest(company.Id, "Assets", null, AccountClassification.Asset)));

        var income = await database.RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().CreateGroupAsync(
                new CreateAccountGroupRequest(company.Id, "Income", null, AccountClassification.Income)));

        async Task<LedgerListItem> CreateLedgerAsync(Guid groupId, string name, BalanceType side)
            => await database.RunAsync(provider =>
                provider.GetRequiredService<IAccountingService>().CreateLedgerAsync(new CreateLedgerRequest
                {
                    CompanyId = company.Id,
                    Name = name,
                    AccountGroupId = groupId,
                    OpeningBalance = 0m,
                    OpeningBalanceType = side,
                }));

        var cash = await CreateLedgerAsync(assets.Id, "Cash", BalanceType.Debit);
        var bank = await CreateLedgerAsync(assets.Id, "HDFC Bank", BalanceType.Debit);
        var sales = await CreateLedgerAsync(income.Id, "Sales", BalanceType.Credit);

        return new Books(company, cash, sales, bank);
    }

    private static CreateVoucherRequest PaymentRequest(
        Books books,
        decimal amount = 1000m,
        DateOnly? date = null,
        string? narration = "Cash sale") => new()
        {
            CompanyId = books.Company.Id,
            VoucherType = VoucherType.Payment,
            Date = date ?? new DateOnly(2026, 4, 10),
            Narration = narration,
            Lines =
            [
                new VoucherLineRequest(books.Cash.Id, amount, 0m),
                new VoucherLineRequest(books.Sales.Id, 0m, amount),
            ],
        };

    [Fact]
    public async Task A_balanced_voucher_is_posted_with_number_lines_and_an_audit_entry()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var books = await OpenBooksAsync(database);

        var posted = await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>()
                .CreateAsync(PaymentRequest(books, 1250.50m)));

        Assert.Equal("PMT-0001", posted.Number);
        Assert.Equal("Payment", posted.TypeDisplay);
        Assert.Equal(1250.50m, posted.Amount);
        Assert.Equal("1,250.50", posted.AmountDisplay);
        Assert.Equal("10 Apr 2026", posted.DateDisplay);
        Assert.Equal(2, posted.Lines.Count);
        Assert.Equal("Cash", posted.Lines[0].LedgerName);
        Assert.Equal("1,250.50", posted.Lines[0].DebitDisplay);
        Assert.Equal(string.Empty, posted.Lines[0].CreditDisplay);
        Assert.Equal("Sales", posted.Lines[1].LedgerName);
        Assert.Equal("1,250.50", posted.Lines[1].CreditDisplay);

        var vouchers = await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().ListAsync(books.Company.Id));
        Assert.Single(vouchers);

        var stored = await database.RunAsync(provider =>
            provider.GetRequiredService<ReTallyDbContext>()
                .Vouchers.AsNoTracking().Include(voucher => voucher.Lines).SingleAsync());
        Assert.Equal(1250.50m, stored.TotalDebit);
        Assert.Equal(1250.50m, stored.TotalCredit);

        var audit = await database.RunAsync(provider =>
            provider.GetRequiredService<ReTallyDbContext>()
                .AuditEntries.Where(entry => entry.EntityName == "Voucher").ToListAsync());
        Assert.Single(audit);
        Assert.Contains("PMT-0001", audit[0].Details, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_unbalanced_voucher_is_rejected_and_nothing_is_saved()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var books = await OpenBooksAsync(database);

        var request = PaymentRequest(books) with
        {
            Lines =
            [
                new VoucherLineRequest(books.Cash.Id, 1000m, 0m),
                new VoucherLineRequest(books.Sales.Id, 0m, 999.99m),
            ],
        };

        await Assert.ThrowsAsync<DomainException>(() => database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().CreateAsync(request)));

        var vouchers = await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().ListAsync(books.Company.Id));
        Assert.Empty(vouchers);
    }

    [Fact]
    public async Task A_voucher_cannot_be_posted_into_a_closed_year()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var books = await OpenBooksAsync(database);

        await database.RunAsync(provider =>
            provider.GetRequiredService<IFinancialYearService>().AddAsync(
                books.Company.Id,
                new AddFinancialYearRequest
                {
                    StartDate = new DateOnly(2027, 4, 1),
                    EndDate = new DateOnly(2028, 3, 31),
                }));

        var years = await database.RunAsync(provider =>
            provider.GetRequiredService<IFinancialYearService>().ListAsync(books.Company.Id));
        var firstYear = Assert.Single(years, year => year.StartDate == new DateOnly(2026, 4, 1));

        await database.RunAsync(provider =>
            provider.GetRequiredService<IFinancialYearService>()
                .CloseAsync(books.Company.Id, firstYear.Id));

        var closedYearRequest = PaymentRequest(books) with { FinancialYearId = firstYear.Id };

        var exception = await Assert.ThrowsAsync<DomainException>(() => database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().CreateAsync(closedYearRequest)));

        Assert.Contains("closed", exception.Message, StringComparison.OrdinalIgnoreCase);

        var vouchers = await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>()
                .ListAsync(books.Company.Id, firstYear.Id));
        Assert.Empty(vouchers);
    }

    [Fact]
    public async Task A_date_outside_the_financial_year_is_rejected()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var books = await OpenBooksAsync(database);

        var exception = await Assert.ThrowsAsync<DomainException>(() => database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().CreateAsync(
                PaymentRequest(books, date: new DateOnly(2025, 12, 31)))));

        Assert.Contains("outside financial year", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_voucher_cannot_use_a_ledger_from_another_company()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var books = await OpenBooksAsync(database);
        var other = await OpenBooksAsync(database, "Zenith Exports");

        var request = PaymentRequest(books) with
        {
            Lines =
            [
                new VoucherLineRequest(books.Cash.Id, 100m, 0m),
                new VoucherLineRequest(other.Sales.Id, 0m, 100m),
            ],
        };

        await Assert.ThrowsAsync<DomainException>(() => database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().CreateAsync(request)));

        var vouchers = await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().ListAsync(books.Company.Id));
        Assert.Empty(vouchers);
    }

    [Fact]
    public async Task Numbers_run_separately_for_each_voucher_type()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var books = await OpenBooksAsync(database);

        var firstPayment = await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().CreateAsync(PaymentRequest(books)));
        var secondPayment = await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().CreateAsync(PaymentRequest(books)));

        var receipt = PaymentRequest(books) with { VoucherType = VoucherType.Receipt };
        var firstReceipt = await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().CreateAsync(receipt));

        Assert.Equal("PMT-0001", firstPayment.Number);
        Assert.Equal("PMT-0002", secondPayment.Number);
        Assert.Equal("RCT-0001", firstReceipt.Number);
    }

    [Fact]
    public async Task Vouchers_survive_an_application_restart()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var books = await OpenBooksAsync(database);

        await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>()
                .CreateAsync(PaymentRequest(books, 875.25m, narration: "Stationery")));

        await database.RestartAsync();

        var vouchers = await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().ListAsync(books.Company.Id));

        var voucher = Assert.Single(vouchers);
        Assert.Equal("PMT-0001", voucher.Number);
        Assert.Equal("Stationery", voucher.Particulars);
        Assert.Equal(875.25m, voucher.Amount);
        Assert.Equal(2, voucher.Lines.Count);
    }

    [Fact]
    public async Task The_register_is_scoped_to_the_company_and_year()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var books = await OpenBooksAsync(database);
        var other = await OpenBooksAsync(database, "Zenith Exports");

        await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().CreateAsync(PaymentRequest(books)));

        var otherVouchers = await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().ListAsync(other.Company.Id));

        Assert.Empty(otherVouchers);
    }
}
