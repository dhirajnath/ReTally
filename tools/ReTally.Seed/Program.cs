using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application;
using ReTally.Application.Abstractions;
using ReTally.Application.Accounting;
using ReTally.Application.Companies;
using ReTally.Application.FinancialYears;
using ReTally.Application.Vouchers;
using ReTally.Domain.Accounting;
using ReTally.Domain.Vouchers;
using ReTally.Infrastructure;
using ReTally.Infrastructure.Persistence;

if (args.Length > 0 && args[0] == "--report")
{
    var reportPath = args.Length > 1 ? Path.GetFullPath(args[1]) : SqliteDatabaseLocation.ResolveDefault();
    Report(reportPath);
    return;
}

var fresh = args.Contains("--fresh");
var pathArguments = args.Where(argument => argument != "--fresh").ToArray();
var databasePath = pathArguments.Length > 0
    ? Path.GetFullPath(pathArguments[0])
    : SqliteDatabaseLocation.ResolveDefault();

Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
if (fresh)
{
    foreach (var suffix in new[] { "", "-wal", "-shm" })
    {
        if (File.Exists(databasePath + suffix))
        {
            File.Delete(databasePath + suffix);
        }
    }
}

var services = new ServiceCollection();
services.AddLogging();
services.AddReTallyApplication();
services.AddReTallyInfrastructure(databasePath);

await using var provider = services.BuildServiceProvider();

Task<T> RunAsync<T>(Func<IServiceProvider, Task<T>> work)
{
    using var scope = provider.CreateScope();
    return work(scope.ServiceProvider);
}

using (var scope = provider.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
}

var created = new List<string>();
var skipped = new List<string>();
var acmeSummary = new List<string>();

var existingCompanies = await RunAsync(provider =>
    provider.GetRequiredService<ICompanyService>().ListAsync());
bool AlreadyPresent(string name) =>
    existingCompanies.Any(company => string.Equals(company.Name, name, StringComparison.OrdinalIgnoreCase));

// ---------------------------------------------------------------- company one
if (AlreadyPresent("Acme Traders"))
{
    skipped.Add("Acme Traders");
}
else
{
    var acme = await RunAsync(provider =>
        provider.GetRequiredService<ICompanyService>().CreateAsync(new CreateCompanyRequest
        {
            Name = "Acme Traders",
            MailingName = "Acme",
            AddressLine1 = "12 Market Road",
            AddressLine2 = "Shivaji Nagar",
            City = "Pune",
            State = "Maharashtra",
            Pincode = "411001",
            Country = "India",
            Phone = "+91 20 4000 1234",
            Email = "accounts@acmetraders.test",
            Gstin = "27ABCDE1234F1Z5",
            Pan = "ABCDE1234F",
            BooksBeginDate = new DateOnly(2025, 4, 1),
            BaseCurrencyCode = "INR",
        }));

    await RunAsync(provider =>
        provider.GetRequiredService<IFinancialYearService>().AddAsync(
            acme.Id,
            new AddFinancialYearRequest
            {
                StartDate = new DateOnly(2026, 4, 1),
                EndDate = new DateOnly(2027, 3, 31),
                Name = "FY 2026-27",
            }));

    var acmeYears = await RunAsync(provider =>
        provider.GetRequiredService<IFinancialYearService>().ListAsync(acme.Id));
    var oldYear = acmeYears.Single(year => year.StartDate == new DateOnly(2025, 4, 1));
    await RunAsync(provider =>
        provider.GetRequiredService<IFinancialYearService>().CloseAsync(acme.Id, oldYear.Id));

    async Task<AccountGroupListItem> GroupAsync(string name, Guid? parentId, AccountClassification? classification)
    {
        return await RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().CreateGroupAsync(
                new CreateAccountGroupRequest(acme.Id, name, parentId, classification)));
    }

    async Task LedgerAsync(
        Guid groupId,
        string name,
        decimal opening,
        BalanceType side = BalanceType.Debit,
        bool billWise = false,
        bool costCentres = false,
        string? costCentre = null)
    {
        await RunAsync(provider =>
            provider.GetRequiredService<IAccountingService>().CreateLedgerAsync(new CreateLedgerRequest
            {
                CompanyId = acme.Id,
                Name = name,
                AccountGroupId = groupId,
                OpeningBalance = opening,
                OpeningBalanceType = side,
                IsBillWise = billWise,
                MaintainCostCentres = costCentres,
                DefaultCostCentre = costCentre,
            }));
    }

    var assets = await GroupAsync("Assets", null, AccountClassification.Asset);
    var currentAssets = await GroupAsync("Current Assets", assets.Id, null);
    var bankAccounts = await GroupAsync("Bank Accounts", currentAssets.Id, null);
    var cashInHand = await GroupAsync("Cash-in-Hand", currentAssets.Id, null);
    var debtors = await GroupAsync("Sundry Debtors", currentAssets.Id, null);

    var liabilities = await GroupAsync("Liabilities", null, AccountClassification.Liability);
    var duties = await GroupAsync("Duties & Taxes", liabilities.Id, null);
    var creditors = await GroupAsync("Sundry Creditors", liabilities.Id, null);

    var equity = await GroupAsync("Equity", null, AccountClassification.Equity);
    var income = await GroupAsync("Income", null, AccountClassification.Income);
    var sales = await GroupAsync("Sales Accounts", income.Id, null);
    var expenses = await GroupAsync("Expenses", null, AccountClassification.Expense);
    var directExpenses = await GroupAsync("Direct Expenses", expenses.Id, null);
    var indirectExpenses = await GroupAsync("Indirect Expenses", expenses.Id, null);

    await LedgerAsync(bankAccounts.Id, "HDFC Bank", 200_000m);
    await LedgerAsync(cashInHand.Id, "Cash", 15_000m);
    await LedgerAsync(debtors.Id, "Sundry Debtors", 80_000m, billWise: true);
    await LedgerAsync(equity.Id, "Capital Account", 250_000m, BalanceType.Credit);
    await LedgerAsync(duties.Id, "GST Payable", 45_000m, BalanceType.Credit);
    await LedgerAsync(creditors.Id, "Sundry Creditors", 0m, BalanceType.Credit);
    await LedgerAsync(sales.Id, "Sales", 0m);
    await LedgerAsync(directExpenses.Id, "Purchases", 0m);
    await LedgerAsync(indirectExpenses.Id, "Salaries", 0m, costCentres: true, costCentre: "Head Office");

    var groups = await RunAsync(provider =>
        provider.GetRequiredService<IAccountingService>().ListGroupsAsync(acme.Id));
    var ledgers = await RunAsync(provider =>
        provider.GetRequiredService<IAccountingService>().ListLedgersAsync(acme.Id, Guid.Empty));

    acmeSummary.Add($"{groups.Count} groups, {ledgers.Count} ledgers");
    acmeSummary.Add("opening Dr " + ledgers.Where(l => l.OpeningBalanceDisplay.EndsWith("Dr")).Sum(l => l.OpeningBalance).ToString("N2"));
    acmeSummary.Add("opening Cr " + ledgers.Where(l => l.OpeningBalanceDisplay.EndsWith("Cr")).Sum(l => l.OpeningBalance).ToString("N2"));
    acmeSummary.Add($"closed year: {oldYear.Name}");

    created.Add("Acme Traders");
}

// ---------------------------------------------------------------- company two
if (AlreadyPresent("Zenith Exports"))
{
    skipped.Add("Zenith Exports");
}
else
{
    var zenith = await RunAsync(provider =>
        provider.GetRequiredService<ICompanyService>().CreateAsync(new CreateCompanyRequest
        {
            Name = "Zenith Exports",
            City = "Mumbai",
            State = "Maharashtra",
            Country = "India",
            Email = "books@zenithexports.test",
            BooksBeginDate = new DateOnly(2026, 1, 1),
            BaseCurrencyCode = "INR",
        }));

    var zenithAssets = await RunAsync(provider =>
        provider.GetRequiredService<IAccountingService>().CreateGroupAsync(
            new CreateAccountGroupRequest(zenith.Id, "Assets", null, AccountClassification.Asset)));

    await RunAsync(provider =>
        provider.GetRequiredService<IAccountingService>().CreateLedgerAsync(new CreateLedgerRequest
        {
            CompanyId = zenith.Id,
            Name = "Export Receivables",
            AccountGroupId = zenithAssets.Id,
            OpeningBalance = 10_000m,
            OpeningBalanceType = BalanceType.Debit,
            IsBillWise = true,
        }));

    created.Add("Zenith Exports");
}

var companies = await RunAsync(provider =>
    provider.GetRequiredService<ICompanyService>().ListAsync());

// ------------------------------------------------------------ demo vouchers
var acmeCompany = companies.FirstOrDefault(company => company.Name == "Acme Traders");
if (acmeCompany is not null)
{
    var ledgerList = await RunAsync(provider =>
        provider.GetRequiredService<IAccountingService>()
            .ListLedgersAsync(acmeCompany.Id, Guid.Empty));
    var existingVouchers = await RunAsync(provider =>
        provider.GetRequiredService<IVoucherService>().ListAsync(acmeCompany.Id));

    if (existingVouchers.Count > 0)
    {
        Console.WriteLine($"Vouchers: {existingVouchers.Count} already posted, left untouched.");
    }
    else if (ledgerList.Count > 0)
    {
        var byName = ledgerList.ToDictionary(ledger => ledger.Name, ledger => ledger.Id);

        async Task PostAsync(
            VoucherType type,
            DateOnly date,
            string narration,
            string debitLedger,
            string creditLedger,
            decimal amount)
        {
            if (!byName.TryGetValue(debitLedger, out var debitId)
                || !byName.TryGetValue(creditLedger, out var creditId))
            {
                Console.WriteLine($"Skipped {type} voucher: missing demo ledger.");
                return;
            }

            var posted = await RunAsync(provider =>
                provider.GetRequiredService<IVoucherService>().CreateAsync(new CreateVoucherRequest
                {
                    CompanyId = acmeCompany.Id,
                    VoucherType = type,
                    Date = date,
                    Narration = narration,
                    Lines =
                    [
                        new VoucherLineRequest(debitId, amount, 0m),
                        new VoucherLineRequest(creditId, 0m, amount),
                    ],
                }));

            Console.WriteLine($"Posted {posted.Number} ({posted.TypeDisplay}) {posted.DateDisplay} {posted.AmountDisplay}");
        }

        await PostAsync(
            VoucherType.Payment,
            new DateOnly(2026, 4, 5),
            "Stock purchase - invoice 118",
            "Purchases",
            "HDFC Bank",
            25_000m);

        await PostAsync(
            VoucherType.Receipt,
            new DateOnly(2026, 4, 10),
            "Collection from customer",
            "HDFC Bank",
            "Sundry Debtors",
            40_000m);

        await PostAsync(
            VoucherType.Journal,
            new DateOnly(2026, 4, 15),
            "Salary paid for March",
            "Salaries",
            "Cash",
            12_000m);
    }
}

Console.WriteLine($"Database: {databasePath}");
Console.WriteLine(created.Count == 0
    ? "Created: (nothing new, data already present)"
    : "Created: " + string.Join(", ", created));
if (skipped.Count > 0)
{
    Console.WriteLine("Left untouched (already present): " + string.Join(", ", skipped));
}

if (acmeSummary.Count > 0)
{
    Console.WriteLine("Acme Traders: " + string.Join("; ", acmeSummary));
}

Console.WriteLine("Companies in database: " + (companies.Count == 0 ? "(none)" : string.Join(", ", companies.Select(c => c.Name))));

static void Report(string path)
{
    Console.WriteLine($"Database: {path}");
    if (!File.Exists(path))
    {
        Console.WriteLine("File does not exist.");
        return;
    }

    using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
    {
        DataSource = path,
        Mode = SqliteOpenMode.ReadOnly,
    }.ToString());
    connection.Open();

    var tables = new List<string>();
    using (var command = connection.CreateCommand())
    {
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            tables.Add(reader.GetString(0));
        }
    }

    foreach (var table in tables.Where(t => !t.StartsWith("sqlite_")))
    {
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"SELECT COUNT(*) FROM \"{table}\"";
            Console.WriteLine($"  {table,-24} {command.ExecuteScalar()}");
        }
        catch (SqliteException)
        {
            Console.WriteLine($"  {table,-24} (not readable)");
        }
    }

    if (tables.Contains("Companies"))
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Name FROM Companies ORDER BY Name";
        using var reader = command.ExecuteReader();
        var names = new List<string>();
        while (reader.Read())
        {
            names.Add(reader.GetString(0));
        }

        Console.WriteLine("Companies: " + (names.Count == 0 ? "(none)" : string.Join(", ", names)));
    }
}
