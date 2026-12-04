using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Companies;
using ReTally.Desktop.Tests.TestSupport;
using ReTally.Desktop.ViewModels;

namespace ReTally.Desktop.Tests.ViewModels;

public class CreateCompanyDialogTests
{
    private static CreateCompanyViewModel Dialog(DesktopTestDatabase database) =>
        new(database.Scopes)
        {
            CompanyName = "Acme Traders",
            MailingName = "Acme",
            City = "Pune",
            Email = "accounts@acme.test",
            BooksBeginDate = new DateTime(2026, 4, 1),
        };

    [Fact]
    public async Task Create_company_dialog_saves_and_persists_across_a_restart()
    {
        await using var database = await DesktopTestDatabase.CreateAsync();
        var dialog = Dialog(database);
        var closedWith = false;
        dialog.CloseRequested += (_, accepted) => closedWith = accepted;

        await dialog.SaveCommand.ExecuteAsync(null);

        Assert.False(dialog.HasError);
        Assert.True(closedWith);
        Assert.NotNull(dialog.CreatedCompany);
        Assert.Equal("Acme Traders", dialog.CreatedCompany!.Name);
        Assert.Equal("FY 2026-27", dialog.CreatedCompany.ActiveFinancialYearName);

        await database.RestartAsync();

        var companies = await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().ListAsync());

        var company = Assert.Single(companies);
        Assert.Equal("Acme Traders", company.Name);
        Assert.Equal(new DateOnly(2026, 4, 1), company.BooksBeginDate);
    }

    [Fact]
    public async Task Create_company_dialog_shows_a_friendly_duplicate_name_message()
    {
        await using var database = await DesktopTestDatabase.CreateAsync();

        var first = Dialog(database);
        await first.SaveCommand.ExecuteAsync(null);
        Assert.False(first.HasError);

        var second = Dialog(database);
        second.CompanyName = "acme traders";
        var closedWith = false;
        second.CloseRequested += (_, accepted) => closedWith = accepted;

        await second.SaveCommand.ExecuteAsync(null);

        Assert.True(second.HasError);
        Assert.Contains("already exists", second.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.False(closedWith);
        Assert.Null(second.CreatedCompany);
    }

    [Fact]
    public async Task Create_company_dialog_reports_invalid_domain_input_without_closing()
    {
        await using var database = await DesktopTestDatabase.CreateAsync();
        var dialog = Dialog(database);
        dialog.Gstin = "NOT-A-GSTIN";
        var closedWith = false;
        dialog.CloseRequested += (_, accepted) => closedWith = accepted;

        await dialog.SaveCommand.ExecuteAsync(null);

        Assert.True(dialog.HasError);
        Assert.Contains("GSTIN", dialog.ErrorMessage, StringComparison.Ordinal);
        Assert.False(closedWith);

        var companies = await database.RunAsync(provider =>
            provider.GetRequiredService<ICompanyService>().ListAsync());

        Assert.Empty(companies);
    }
}
