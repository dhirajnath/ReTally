using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Accounting;
using ReTally.Application.FinancialYears;
using ReTally.Desktop.Services;
using ReTally.Domain.Accounting;
using ReTally.Domain.Common;

namespace ReTally.Desktop.ViewModels;

public sealed record LedgerGroupOption(Guid Id, string Display);

public sealed record BalanceTypeOption(BalanceType Value, string Display);

public partial class CreateLedgerViewModel : ObservableObject
{
    private readonly ScopedExecutor _scopes;

    public CreateLedgerViewModel(ScopedExecutor scopes)
    {
        _scopes = scopes;
    }

    public event EventHandler<bool>? CloseRequested;

    public ObservableCollection<LedgerGroupOption> GroupOptions { get; } = [];

    public IReadOnlyList<BalanceTypeOption> BalanceTypes { get; } =
    [
        new(BalanceType.Debit, "Debit (Dr)"),
        new(BalanceType.Credit, "Credit (Cr)"),
    ];

    [ObservableProperty]
    private Guid companyId;

    [ObservableProperty]
    private string ledgerName = string.Empty;

    [ObservableProperty]
    private LedgerGroupOption? selectedGroup;

    [ObservableProperty]
    private string openingBalanceText = "0.00";

    [ObservableProperty]
    private BalanceTypeOption? selectedBalanceType;

    [ObservableProperty]
    private bool isBillWise;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSetCostCentre))]
    private bool maintainCostCentres;

    [ObservableProperty]
    private string? defaultCostCentre;

    [ObservableProperty]
    private string financialYearLabel = "-";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? errorMessage;

    [ObservableProperty]
    private bool isSaving;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool CanSetCostCentre => MaintainCostCentres;

    public bool HasGroups => GroupOptions.Count > 0;

    public async Task LoadAsync(Guid companyId)
    {
        CompanyId = companyId;
        SelectedBalanceType = BalanceTypes[0];

        try
        {
            var groups = await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IAccountingService>()
                        .ListGroupsAsync(companyId, cancellationToken));

            GroupOptions.Clear();
            foreach (var group in groups)
            {
                GroupOptions.Add(new LedgerGroupOption(
                    group.Id,
                    $"{group.HierarchyPath}  ({group.ClassificationDisplay})"));
            }

            SelectedGroup = GroupOptions.FirstOrDefault();

            var years = await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IFinancialYearService>()
                        .ListAsync(companyId, cancellationToken));

            var active = years.FirstOrDefault(year => year.IsActive);
            FinancialYearLabel = active is null
                ? "No active financial year"
                : $"{active.Name} ({active.RangeDisplay})";

            if (GroupOptions.Count == 0)
            {
                ErrorMessage = "Create an account group before adding a ledger.";
            }

            OnPropertyChanged(nameof(HasGroups));
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ledgers could not be prepared: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(LedgerName))
        {
            ErrorMessage = "Ledger name is required.";
            return;
        }

        if (SelectedGroup is not { } group)
        {
            ErrorMessage = "Select the account group this ledger belongs to.";
            return;
        }

        if (!decimal.TryParse(
                OpeningBalanceText,
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out var openingBalance))
        {
            ErrorMessage = "Opening balance must be a number, for example 12500.00.";
            return;
        }

        IsSaving = true;
        try
        {
            var request = new CreateLedgerRequest
            {
                CompanyId = CompanyId,
                Name = LedgerName,
                AccountGroupId = group.Id,
                OpeningBalance = openingBalance,
                OpeningBalanceType = SelectedBalanceType?.Value ?? BalanceType.Debit,
                IsBillWise = IsBillWise,
                MaintainCostCentres = MaintainCostCentres,
                DefaultCostCentre = MaintainCostCentres ? DefaultCostCentre : null,
            };

            await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IAccountingService>()
                        .CreateLedgerAsync(request, cancellationToken));

            CloseRequested?.Invoke(this, true);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"The ledger could not be created: {ex.Message}";
        }
        finally
        {
            IsSaving = false;
        }
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);
}
