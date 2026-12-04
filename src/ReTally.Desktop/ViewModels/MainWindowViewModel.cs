using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Abstractions;
using ReTally.Application.Accounting;
using ReTally.Application.Companies;
using ReTally.Application.FinancialYears;
using ReTally.Application.Reports;
using ReTally.Application.Vouchers;
using ReTally.Desktop.Services;
using ReTally.Domain.Common;

namespace ReTally.Desktop.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly ScopedExecutor _scopes;
    private readonly ICompanyDialogService _dialogs;
    private readonly IFinancialYearDialogService _yearDialogs;
    private readonly IAccountingDialogService _accountingDialogs;
    private readonly IBackupDialogService _backupDialogs;

    public MainWindowViewModel(
        ScopedExecutor scopes,
        ICompanyDialogService dialogs,
        IFinancialYearDialogService yearDialogs,
        IAccountingDialogService accountingDialogs,
        IBackupDialogService backupDialogs,
        string databasePath)
    {
        _scopes = scopes;
        _dialogs = dialogs;
        _yearDialogs = yearDialogs;
        _accountingDialogs = accountingDialogs;
        _backupDialogs = backupDialogs;
        DatabasePath = databasePath;
    }

    public ObservableCollection<CompanyListItem> Companies { get; } = [];

    public ObservableCollection<FinancialYearListItem> FinancialYears { get; } = [];

    public ObservableCollection<AccountGroupListItem> AccountGroups { get; } = [];

    public ObservableCollection<LedgerListItem> Ledgers { get; } = [];

    public ObservableCollection<VoucherListItem> Vouchers { get; } = [];

    public ObservableCollection<TrialBalanceRow> TrialBalanceRows { get; } = [];

    public string DatabasePath { get; }

    public string PageTitle => IsDashboardVisible
        ? "Dashboard"
        : IsCompaniesVisible
            ? "Companies"
            : IsFinancialYearsVisible
                ? "Financial years"
                : IsVouchersVisible
                    ? "Vouchers"
                    : IsTrialBalanceVisible ? "Trial balance" : "Groups & ledgers";

    public string PageSubtitle => IsDashboardVisible
        ? "A snapshot of the books currently open on this computer"
        : IsCompaniesVisible
            ? "Create, review and open the companies kept in this database"
            : IsFinancialYearsVisible
                ? "Open, switch and close the accounting periods of the selected company"
                : IsVouchersVisible
                    ? "Post balanced payment, receipt, journal and contra vouchers"
                    : IsTrialBalanceVisible
                        ? "Opening balances and posted vouchers totalled by ledger"
                        : "Build the chart of accounts and file ledgers under the right group";

    public string AccountingCompanyLabel => SelectedCompany?.Name ?? "No company selected";

    public string AccountingCompanyHint => SelectedCompany is null
        ? "Select a company to manage its groups and ledgers."
        : $"Chart of accounts for {SelectedCompany.Name}. " +
          $"Ledger openings belong to {SelectedCompany.ActiveFinancialYearName}.";

    public string AccountGroupSummary => AccountGroups.Count == 0
        ? "No groups yet"
        : AccountGroups.Count == 1 ? "1 group" : $"{AccountGroups.Count} groups";

    public string LedgerSummary => Ledgers.Count == 0
        ? "No ledgers in the active year"
        : $"{Ledgers.Count} " + (Ledgers.Count == 1 ? "ledger" : "ledgers") +
          $" in {SelectedCompany?.ActiveFinancialYearName}";

    public bool HasAccountGroups => AccountGroups.Count > 0;

    public bool HasNoAccountGroups => AccountGroups.Count == 0;

    public bool HasLedgers => Ledgers.Count > 0;

    public bool HasNoLedgers => Ledgers.Count == 0;

    public string VouchersCompanyHint => SelectedCompany is null
        ? "Select a company to review and post its vouchers."
        : $"Voucher register for {SelectedCompany.Name} in {SelectedCompany.ActiveFinancialYearName}. " +
          "Every voucher must balance before it is saved.";

    public string VoucherSummary => Vouchers.Count == 0
        ? "No vouchers yet"
        : $"{Vouchers.Count} " + (Vouchers.Count == 1 ? "voucher" : "vouchers") +
          $" in {SelectedCompany?.ActiveFinancialYearName}";

    public bool HasVouchers => Vouchers.Count > 0;

    public bool HasNoVouchers => Vouchers.Count == 0;

    public bool HasTrialBalance => TrialBalance is not null;

    public bool HasTrialBalanceRows => TrialBalanceRows.Count > 0;

    public bool HasNoTrialBalanceRows => TrialBalanceRows.Count == 0;

    public string TrialBalanceTitle => TrialBalance?.CompanyName
        ?? SelectedCompany?.Name
        ?? "No company selected";

    public string TrialBalanceSubtitle => TrialBalance is null
        ? "Select a company to build its trial balance."
        : $"{TrialBalance.FinancialYearName}  ·  {TrialBalance.PeriodDisplay}";

    public bool HasCompanies => Companies.Count > 0;

    public bool HasNoCompanies => Companies.Count == 0;

    public bool HasSelectedCompany => SelectedCompany is not null;

    public bool HasNoSelectedCompany => SelectedCompany is null;

    public bool HasFinancialYears => FinancialYears.Count > 0;

    public bool HasNoFinancialYears => FinancialYears.Count == 0;

    public string ActiveCompanyLabel => SelectedCompany?.Name ?? "No company selected";

    public string ActiveFinancialYearLabel => SelectedCompany is null
        ? "No financial year"
        : $"{SelectedCompany.ActiveFinancialYearName}  ·  {SelectedCompany.FinancialYearRange}";

    public string SelectedCompanyBooksBegin => SelectedCompany?.BooksBeginDisplay ?? "-";

    public string SelectedCompanyCreated => SelectedCompany?.CreatedDisplay ?? "-";

    public string SelectedCompanyCurrency => SelectedCompany?.BaseCurrencyCode ?? "-";

    public string SelectedCompanyFinancialYearCount => SelectedCompany is null
        ? "-"
        : SelectedCompany.FinancialYearCount.ToString();

    public string FinancialYearsCompanyLabel => SelectedCompany?.Name ?? "No company selected";

    public string FinancialYearsCompanyHint => SelectedCompany is null
        ? "Select a company on the Companies page to manage its financial years."
        : $"{SelectedCompany.FinancialYearCount} " +
          (SelectedCompany.FinancialYearCount == 1 ? "year" : "years") +
          " kept for this company. Only one year can be active at a time.";

    public string SelectedFinancialYearStatus => SelectedFinancialYear?.StatusDisplay ?? "-";

    public string SelectedFinancialYearRange => SelectedFinancialYear?.RangeDisplay ?? "-";

    public bool CanActivateSelectedFinancialYear => SelectedFinancialYear?.CanActivate ?? false;

    public bool CanCloseSelectedFinancialYear => SelectedFinancialYear?.CanClose ?? false;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageTitle))]
    [NotifyPropertyChangedFor(nameof(PageSubtitle))]
    private bool isDashboardVisible = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageTitle))]
    [NotifyPropertyChangedFor(nameof(PageSubtitle))]
    private bool isCompaniesVisible;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageTitle))]
    [NotifyPropertyChangedFor(nameof(PageSubtitle))]
    private bool isFinancialYearsVisible;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageTitle))]
    [NotifyPropertyChangedFor(nameof(PageSubtitle))]
    private bool isAccountingVisible;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageTitle))]
    [NotifyPropertyChangedFor(nameof(PageSubtitle))]
    private bool isVouchersVisible;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageTitle))]
    [NotifyPropertyChangedFor(nameof(PageSubtitle))]
    private bool isTrialBalanceVisible;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTrialBalance))]
    [NotifyPropertyChangedFor(nameof(TrialBalanceTitle))]
    [NotifyPropertyChangedFor(nameof(TrialBalanceSubtitle))]
    private TrialBalanceReport? trialBalance;

    [ObservableProperty]
    private AccountGroupListItem? selectedAccountGroup;

    [ObservableProperty]
    private VoucherListItem? selectedVoucher;

    [ObservableProperty]
    private LedgerListItem? selectedLedger;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedCompany))]
    [NotifyPropertyChangedFor(nameof(HasNoSelectedCompany))]
    [NotifyPropertyChangedFor(nameof(ActiveCompanyLabel))]
    [NotifyPropertyChangedFor(nameof(ActiveFinancialYearLabel))]
    [NotifyPropertyChangedFor(nameof(SelectedCompanyBooksBegin))]
    [NotifyPropertyChangedFor(nameof(SelectedCompanyCreated))]
    [NotifyPropertyChangedFor(nameof(SelectedCompanyCurrency))]
    [NotifyPropertyChangedFor(nameof(SelectedCompanyFinancialYearCount))]
    [NotifyPropertyChangedFor(nameof(FinancialYearsCompanyLabel))]
    [NotifyPropertyChangedFor(nameof(FinancialYearsCompanyHint))]
    [NotifyPropertyChangedFor(nameof(AccountingCompanyLabel))]
    [NotifyPropertyChangedFor(nameof(AccountingCompanyHint))]
    [NotifyPropertyChangedFor(nameof(LedgerSummary))]
    private CompanyListItem? selectedCompany;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedFinancialYearStatus))]
    [NotifyPropertyChangedFor(nameof(SelectedFinancialYearRange))]
    [NotifyPropertyChangedFor(nameof(CanActivateSelectedFinancialYear))]
    [NotifyPropertyChangedFor(nameof(CanCloseSelectedFinancialYear))]
    private FinancialYearListItem? selectedFinancialYear;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTopBarHidden))]
    private bool isTopBarVisible = true;

    public bool IsTopBarHidden => !IsTopBarVisible;

    [ObservableProperty]
    private bool isNavigationPaneVisible = true;

    [ObservableProperty]
    private bool isStatusBarVisible = true;

    [ObservableProperty]
    private bool isHomeRibbonTabSelected = true;

    [ObservableProperty]
    private bool isViewRibbonTabSelected;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? errorMessage;

    [ObservableProperty]
    private string statusMessage = "Starting ReTally...";

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    partial void OnSelectedCompanyChanged(CompanyListItem? value)
    {
        FinancialYears.Clear();
        SelectedFinancialYear = null;
        NotifyFinancialYearsChanged();

        AccountGroups.Clear();
        Ledgers.Clear();
        NotifyAccountingChanged();

        Vouchers.Clear();
        SelectedVoucher = null;
        NotifyVouchersChanged();

        TrialBalance = null;
        TrialBalanceRows.Clear();
        OnPropertyChanged(nameof(HasTrialBalanceRows));
        OnPropertyChanged(nameof(HasNoTrialBalanceRows));

        if (value is not null)
        {
            _ = LoadFinancialYearsAsync(value.Id);
            _ = ReloadAccountingAsync(value.Id);
            _ = ReloadVouchersAsync(value.Id);
        }
    }

    [RelayCommand]
    public async Task InitializeAsync()
    {
        await LoadCompaniesAsync();
        StatusMessage = Companies.Count == 0
            ? "No companies yet. Create your first company to start keeping books."
            : $"Loaded {Companies.Count} " + (Companies.Count == 1 ? "company." : "companies.");
    }

    [RelayCommand]
    private void ShowHomeRibbonTab()
    {
        IsHomeRibbonTabSelected = true;
        IsViewRibbonTabSelected = false;
    }

    [RelayCommand]
    private void ShowViewRibbonTab()
    {
        IsHomeRibbonTabSelected = false;
        IsViewRibbonTabSelected = true;
    }

    [RelayCommand]
    private void ToggleTopBar() => IsTopBarVisible = !IsTopBarVisible;

    [RelayCommand]
    private void ShowDashboard()
    {
        IsDashboardVisible = true;
        IsCompaniesVisible = false;
        IsFinancialYearsVisible = false;
        IsAccountingVisible = false;
        IsVouchersVisible = false;
        IsTrialBalanceVisible = false;
    }

    [RelayCommand]
    private void ShowCompanies()
    {
        IsDashboardVisible = false;
        IsCompaniesVisible = true;
        IsFinancialYearsVisible = false;
        IsAccountingVisible = false;
        IsVouchersVisible = false;
        IsTrialBalanceVisible = false;
    }

    [RelayCommand]
    private void ShowFinancialYears()
    {
        IsDashboardVisible = false;
        IsCompaniesVisible = false;
        IsFinancialYearsVisible = true;
        IsAccountingVisible = false;
        IsVouchersVisible = false;
        IsTrialBalanceVisible = false;
    }

    [RelayCommand]
    private void ShowAccounting()
    {
        IsDashboardVisible = false;
        IsCompaniesVisible = false;
        IsFinancialYearsVisible = false;
        IsAccountingVisible = true;
        IsVouchersVisible = false;
        IsTrialBalanceVisible = false;

        if (SelectedCompany is { } company)
        {
            _ = ReloadAccountingAsync(company.Id);
        }
    }

    [RelayCommand]
    private void ShowVouchers()
    {
        IsDashboardVisible = false;
        IsCompaniesVisible = false;
        IsFinancialYearsVisible = false;
        IsAccountingVisible = false;
        IsVouchersVisible = true;
        IsTrialBalanceVisible = false;

        if (SelectedCompany is { } company)
        {
            _ = ReloadVouchersAsync(company.Id);
        }
    }

    [RelayCommand]
    private void ShowTrialBalance()
    {
        IsDashboardVisible = false;
        IsCompaniesVisible = false;
        IsFinancialYearsVisible = false;
        IsAccountingVisible = false;
        IsVouchersVisible = false;
        IsTrialBalanceVisible = true;

        if (SelectedCompany is { } company)
        {
            _ = ReloadTrialBalanceAsync(company.Id);
        }
    }

    [RelayCommand]
    private void RefreshTrialBalance()
    {
        if (SelectedCompany is { } company)
        {
            _ = ReloadTrialBalanceAsync(company.Id);
            StatusMessage = "Trial balance refreshed.";
        }
    }

    [RelayCommand]
    private async Task BackupDatabaseAsync()
    {
        ErrorMessage = null;

        var suggested = $"retally-backup-{DateTime.Now:yyyy-MM-dd-HHmm}.db";
        var destination = _backupDialogs.ChooseDestination(suggested);
        if (string.IsNullOrWhiteSpace(destination))
        {
            return;
        }

        IsBusy = true;
        try
        {
            var saved = await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IDatabaseBackupService>()
                        .BackupAsync(destination, cancellationToken));

            StatusMessage = $"Database backed up to {saved}.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Backup failed: {ex.Message}";
            StatusMessage = "Backup failed.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CreateAccountGroupAsync()
    {
        if (SelectedCompany is not { } company)
        {
            ErrorMessage = "Select a company before adding an account group.";
            return;
        }

        ErrorMessage = null;
        if (!await _accountingDialogs.ShowCreateGroupAsync(company.Id))
        {
            return;
        }

        await ReloadAccountingAsync(company.Id);
        StatusMessage = "Account group created.";
    }

    [RelayCommand]
    private async Task CreateLedgerAsync()
    {
        if (SelectedCompany is not { } company)
        {
            ErrorMessage = "Select a company before adding a ledger.";
            return;
        }

        if (AccountGroups.Count == 0)
        {
            ErrorMessage = "Create an account group before adding a ledger.";
            return;
        }

        ErrorMessage = null;
        if (!await _accountingDialogs.ShowCreateLedgerAsync(company.Id))
        {
            return;
        }

        await ReloadAccountingAsync(company.Id);
        StatusMessage = "Ledger created with its opening balance.";
    }

    [RelayCommand]
    private async Task CreateVoucherAsync()
    {
        if (SelectedCompany is not { } company)
        {
            ErrorMessage = "Select a company before posting a voucher.";
            return;
        }

        if (Ledgers.Count < 2)
        {
            ErrorMessage = "Create at least two ledgers before posting a voucher.";
            return;
        }

        ErrorMessage = null;
        if (!await _accountingDialogs.ShowCreateVoucherAsync(company.Id))
        {
            return;
        }

        await ReloadVouchersAsync(company.Id);
        StatusMessage = "Voucher posted.";
    }

    [RelayCommand]
    private void RefreshVouchers()
    {
        if (SelectedCompany is { } company)
        {
            _ = ReloadVouchersAsync(company.Id);
            StatusMessage = "Vouchers refreshed.";
        }
    }

    [RelayCommand]
    private void RefreshAccounting()
    {
        if (SelectedCompany is { } company)
        {
            _ = ReloadAccountingAsync(company.Id);
            StatusMessage = "Groups and ledgers refreshed.";
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadCompaniesAsync();
        StatusMessage = $"Company list refreshed ({Companies.Count} total).";
    }

    [RelayCommand]
    private async Task CreateCompanyAsync()
    {
        ErrorMessage = null;

        var created = await _dialogs.ShowCreateCompanyAsync();
        if (created is null)
        {
            return;
        }

        await LoadCompaniesAsync(created.Id);
        ShowCompanies();
        StatusMessage =
            $"Company '{created.Name}' created with financial year {created.ActiveFinancialYearName}.";
    }

    [RelayCommand]
    private async Task AddFinancialYearAsync()
    {
        if (SelectedCompany is not { } company)
        {
            ErrorMessage = "Select a company before opening a financial year.";
            return;
        }

        var suggestedStart = FinancialYears.Count == 0
            ? company.BooksBeginDate
            : FinancialYears.Max(year => year.EndDate).AddDays(1);

        if (!await _yearDialogs.ShowAddFinancialYearAsync(company.Id, suggestedStart))
        {
            return;
        }

        await ReloadFinancialYearsAsync(company.Id);
        await LoadCompaniesAsync(company.Id);
        StatusMessage = "Financial year opened and set active.";
    }

    [RelayCommand]
    private async Task ActivateFinancialYearAsync()
    {
        if (SelectedCompany is not { } company || SelectedFinancialYear is not { } year)
        {
            return;
        }

        await ChangeYearsAsync(
            service => service.SetActiveAsync(company.Id, year.Id),
            $"Financial year '{year.Name}' is now the active period.");
    }

    [RelayCommand]
    private async Task CloseFinancialYearAsync()
    {
        if (SelectedCompany is not { } company || SelectedFinancialYear is not { } year)
        {
            return;
        }

        var confirmed = _yearDialogs.Confirm(
            $"Close financial year '{year.Name}' ({year.RangeDisplay})?\n\n" +
            "A closed year cannot be reopened or made active again.",
            "Close financial year");

        if (!confirmed)
        {
            return;
        }

        await ChangeYearsAsync(
            service => service.CloseAsync(company.Id, year.Id),
            $"Financial year '{year.Name}' closed.");
    }

    [RelayCommand]
    private void RefreshFinancialYears()
    {
        if (SelectedCompany is { } company)
        {
            _ = ReloadFinancialYearsAsync(company.Id);
            StatusMessage = "Financial years refreshed.";
        }
    }

    private async Task ChangeYearsAsync(
        Func<IFinancialYearService, Task<IReadOnlyList<FinancialYearListItem>>> operation,
        string successMessage)
    {
        IsBusy = true;
        ErrorMessage = null;

        try
        {
            var years = await _scopes.RunAsync(
                (provider, _) => operation(provider.GetRequiredService<IFinancialYearService>()));

            ApplyYears(years);

            if (SelectedCompany is { } company)
            {
                await LoadCompaniesAsync(company.Id);
                await ReloadAccountingAsync(company.Id);
            }

            StatusMessage = successMessage;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            StatusMessage = "The financial year change was rejected.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not update financial years: {ex.Message}";
            StatusMessage = "Financial year update failed.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ReloadFinancialYearsAsync(Guid companyId)
    {
        try
        {
            var years = await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IFinancialYearService>()
                        .ListAsync(companyId, cancellationToken));

            ApplyYears(years);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load financial years: {ex.Message}";
        }
    }

    private async Task LoadFinancialYearsAsync(Guid companyId) => await ReloadFinancialYearsAsync(companyId);

    private void ApplyYears(IReadOnlyList<FinancialYearListItem> years)
    {
        FinancialYears.Clear();
        foreach (var year in years)
        {
            FinancialYears.Add(year);
        }

        SelectedFinancialYear = FinancialYears.FirstOrDefault(year => year.IsActive)
            ?? FinancialYears.LastOrDefault();

        NotifyFinancialYearsChanged();
    }

    private void NotifyFinancialYearsChanged()
    {
        OnPropertyChanged(nameof(HasFinancialYears));
        OnPropertyChanged(nameof(HasNoFinancialYears));
    }

    private async Task ReloadAccountingAsync(Guid companyId)
    {
        try
        {
            var groups = await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IAccountingService>()
                        .ListGroupsAsync(companyId, cancellationToken));

            var ledgers = await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IAccountingService>()
                        .ListLedgersAsync(companyId, Guid.Empty, cancellationToken));

            AccountGroups.Clear();
            foreach (var group in groups)
            {
                AccountGroups.Add(group);
            }

            Ledgers.Clear();
            foreach (var ledger in ledgers)
            {
                Ledgers.Add(ledger);
            }

            SelectedAccountGroup = AccountGroups.FirstOrDefault();
            NotifyAccountingChanged();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load groups and ledgers: {ex.Message}";
        }
    }

    private async Task ReloadVouchersAsync(Guid companyId)
    {
        try
        {
            var vouchers = await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IVoucherService>()
                        .ListAsync(companyId, Guid.Empty, cancellationToken));

            var selectedId = SelectedVoucher?.Id;

            Vouchers.Clear();
            foreach (var voucher in vouchers)
            {
                Vouchers.Add(voucher);
            }

            SelectedVoucher = Vouchers.FirstOrDefault(voucher => voucher.Id == selectedId)
                ?? Vouchers.FirstOrDefault();

            NotifyVouchersChanged();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load vouchers: {ex.Message}";
        }
    }

    private async Task ReloadTrialBalanceAsync(Guid companyId)
    {
        try
        {
            var report = await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<ITrialBalanceService>()
                        .GetAsync(companyId, Guid.Empty, cancellationToken));

            TrialBalance = report;

            TrialBalanceRows.Clear();
            foreach (var row in report.Rows)
            {
                TrialBalanceRows.Add(row);
            }

            OnPropertyChanged(nameof(HasTrialBalanceRows));
            OnPropertyChanged(nameof(HasNoTrialBalanceRows));
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not build the trial balance: {ex.Message}";
        }
    }

    private void NotifyVouchersChanged()
    {
        OnPropertyChanged(nameof(HasVouchers));
        OnPropertyChanged(nameof(HasNoVouchers));
        OnPropertyChanged(nameof(VoucherSummary));
        OnPropertyChanged(nameof(VouchersCompanyHint));
    }

    private void NotifyAccountingChanged()
    {
        OnPropertyChanged(nameof(HasAccountGroups));
        OnPropertyChanged(nameof(HasNoAccountGroups));
        OnPropertyChanged(nameof(HasLedgers));
        OnPropertyChanged(nameof(HasNoLedgers));
        OnPropertyChanged(nameof(AccountGroupSummary));
        OnPropertyChanged(nameof(LedgerSummary));
        OnPropertyChanged(nameof(AccountingCompanyHint));
    }

    private async Task LoadCompaniesAsync(Guid? selectCompanyId = null)
    {
        IsBusy = true;
        ErrorMessage = null;

        try
        {
            var companies = await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<ICompanyService>().ListAsync(cancellationToken));

            var wantedId = selectCompanyId ?? SelectedCompany?.Id;

            Companies.Clear();
            foreach (var company in companies)
            {
                Companies.Add(company);
            }

            SelectedCompany = Companies.FirstOrDefault(company => company.Id == wantedId)
                ?? Companies.FirstOrDefault();

            OnPropertyChanged(nameof(HasCompanies));
            OnPropertyChanged(nameof(HasNoCompanies));
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load companies: {ex.Message}";
            StatusMessage = "Loading companies failed.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
