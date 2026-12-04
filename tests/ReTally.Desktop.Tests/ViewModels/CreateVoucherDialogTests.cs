using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Accounting;
using ReTally.Application.Companies;
using ReTally.Application.Vouchers;
using ReTally.Desktop.Tests.TestSupport;
using ReTally.Desktop.ViewModels;
using ReTally.Domain.Accounting;
using ReTally.Domain.Vouchers;

namespace ReTally.Desktop.Tests.ViewModels;

public class CreateVoucherDialogTests
{
    private sealed record Ledgers(Guid CompanyId, Guid CashId, Guid SalesId);

    private static async Task<Ledgers> CreateLedgersAsync(DesktopTestDatabase database)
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

        async Task<Guid> CreateLedgerAsync(Guid groupId, string name)
            => (await database.RunAsync(provider =>
                provider.GetRequiredService<IAccountingService>().CreateLedgerAsync(new CreateLedgerRequest
                {
                    CompanyId = company.Id,
                    Name = name,
                    AccountGroupId = groupId,
                    OpeningBalance = 0m,
                }))).Id;

        var cash = await CreateLedgerAsync(assets.Id, "Cash");
        var sales = await CreateLedgerAsync(income.Id, "Sales");

        return new Ledgers(company.Id, cash, sales);
    }

    private static async Task<CreateVoucherViewModel> OpenDialogAsync(
        DesktopTestDatabase database,
        Ledgers ledgers)
    {
        var dialog = new CreateVoucherViewModel(database.Scopes);
        await dialog.LoadAsync(ledgers.CompanyId);
        return dialog;
    }

    [Fact]
    public async Task Balanced_lines_make_the_voucher_postable_and_save_it()
    {
        await using var database = await DesktopTestDatabase.CreateAsync();
        var ledgers = await CreateLedgersAsync(database);
        var dialog = await OpenDialogAsync(database, ledgers);

        Assert.Equal(2, dialog.Lines.Count);

        dialog.Lines[0].SelectedLedger = dialog.LedgerOptions.Single(option => option.Id == ledgers.CashId);
        dialog.Lines[0].DebitText = "1500.25";
        dialog.Lines[1].SelectedLedger = dialog.LedgerOptions.Single(option => option.Id == ledgers.SalesId);
        dialog.Lines[1].CreditText = "1500.25";

        Assert.True(dialog.IsBalanced);
        Assert.Equal("1,500.25", dialog.TotalDebitDisplay);
        Assert.Equal("1,500.25", dialog.TotalCreditDisplay);

        var closedWith = false;
        dialog.CloseRequested += (_, accepted) => closedWith = accepted;

        await dialog.SaveCommand.ExecuteAsync(null);

        Assert.False(dialog.HasError, dialog.ErrorMessage);
        Assert.True(closedWith);

        var vouchers = await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().ListAsync(ledgers.CompanyId));

        var voucher = Assert.Single(vouchers);
        Assert.Equal(VoucherType.Payment, VoucherType.Payment);
        Assert.Equal(1500.25m, voucher.Amount);
        Assert.Equal("PMT-0001", voucher.Number);
    }

    [Fact]
    public async Task An_unbalanced_entry_reports_the_difference_and_saves_nothing()
    {
        await using var database = await DesktopTestDatabase.CreateAsync();
        var ledgers = await CreateLedgersAsync(database);
        var dialog = await OpenDialogAsync(database, ledgers);

        dialog.Lines[0].SelectedLedger = dialog.LedgerOptions.Single(option => option.Id == ledgers.CashId);
        dialog.Lines[0].DebitText = "500";
        dialog.Lines[1].SelectedLedger = dialog.LedgerOptions.Single(option => option.Id == ledgers.SalesId);
        dialog.Lines[1].CreditText = "450";

        Assert.False(dialog.IsBalanced);
        Assert.Contains("Difference 50.00", dialog.BalanceStatus, StringComparison.Ordinal);

        var closedWith = false;
        dialog.CloseRequested += (_, accepted) => closedWith = accepted;

        await dialog.SaveCommand.ExecuteAsync(null);

        Assert.True(dialog.HasError);
        Assert.Contains("not balanced", dialog.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.False(closedWith);

        var vouchers = await database.RunAsync(provider =>
            provider.GetRequiredService<IVoucherService>().ListAsync(ledgers.CompanyId));

        Assert.Empty(vouchers);
    }

    [Fact]
    public async Task Adding_and_removing_lines_updates_the_totals()
    {
        await using var database = await DesktopTestDatabase.CreateAsync();
        var ledgers = await CreateLedgersAsync(database);
        var dialog = await OpenDialogAsync(database, ledgers);

        dialog.AddLineCommand.Execute(null);
        Assert.Equal(3, dialog.Lines.Count);

        dialog.Lines[2].DebitText = "100";
        dialog.Lines[2].CreditText = "100";

        dialog.RemoveLineCommand.Execute(dialog.Lines[2]);
        Assert.Equal(2, dialog.Lines.Count);
    }
}
