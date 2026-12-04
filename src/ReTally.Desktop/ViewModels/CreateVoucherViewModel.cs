using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Accounting;
using ReTally.Application.FinancialYears;
using ReTally.Application.Vouchers;
using ReTally.Desktop.Services;
using ReTally.Domain.Common;
using ReTally.Domain.Vouchers;

namespace ReTally.Desktop.ViewModels;

public sealed record VoucherTypeOption(VoucherType Value, string Display);

public sealed record VoucherLedgerOption(Guid Id, string Display);

public partial class VoucherLineEditor : ObservableObject
{
    [ObservableProperty]
    private VoucherLedgerOption? selectedLedger;

    /// <summary>Amount typed on the debit side; blank means zero.</summary>
    [ObservableProperty]
    private string debitText = string.Empty;

    /// <summary>Amount typed on the credit side; blank means zero.</summary>
    [ObservableProperty]
    private string creditText = string.Empty;
}

public partial class CreateVoucherViewModel : ObservableObject
{
    private readonly ScopedExecutor _scopes;

    public CreateVoucherViewModel(ScopedExecutor scopes)
    {
        _scopes = scopes;
    }

    public event EventHandler<bool>? CloseRequested;

    public ObservableCollection<VoucherLedgerOption> LedgerOptions { get; } = [];

    public ObservableCollection<VoucherLineEditor> Lines { get; } = [];

    public IReadOnlyList<VoucherTypeOption> VoucherTypes { get; } =
    [
        new(VoucherType.Payment, "Payment"),
        new(VoucherType.Receipt, "Receipt"),
        new(VoucherType.Journal, "Journal"),
        new(VoucherType.Contra, "Contra"),
    ];

    [ObservableProperty]
    private Guid companyId;

    [ObservableProperty]
    private VoucherTypeOption? selectedVoucherType;

    [ObservableProperty]
    private DateTime? voucherDate = DateTime.Today;

    [ObservableProperty]
    private string? narration;

    [ObservableProperty]
    private string financialYearLabel = "-";

    [ObservableProperty]
    private string totalDebitDisplay = "0.00";

    [ObservableProperty]
    private string totalCreditDisplay = "0.00";

    [ObservableProperty]
    private string balanceStatus = "Enter the debit and credit amounts";

    [ObservableProperty]
    private bool isBalanced;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? errorMessage;

    [ObservableProperty]
    private bool isSaving;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasLedgers => LedgerOptions.Count > 0;

    public async Task LoadAsync(Guid companyId)
    {
        CompanyId = companyId;
        SelectedVoucherType = VoucherTypes[0];

        try
        {
            var ledgers = await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IAccountingService>()
                        .ListLedgersAsync(companyId, Guid.Empty, cancellationToken));

            LedgerOptions.Clear();
            foreach (var ledger in ledgers)
            {
                LedgerOptions.Add(new VoucherLedgerOption(
                    ledger.Id,
                    $"{ledger.Name}  ({ledger.GroupPath})"));
            }

            var years = await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IFinancialYearService>()
                        .ListAsync(companyId, cancellationToken));

            var active = years.FirstOrDefault(year => year.IsActive);
            FinancialYearLabel = active is null
                ? "No active financial year"
                : $"{active.Name} ({active.RangeDisplay})";

            var defaultDate = DateTime.Today;
            if (active is not null)
            {
                var start = active.StartDate.ToDateTime(TimeOnly.MinValue);
                var end = active.EndDate.ToDateTime(TimeOnly.MinValue);

                if (defaultDate < start)
                {
                    defaultDate = start;
                }
                else if (defaultDate > end)
                {
                    defaultDate = end;
                }
            }

            VoucherDate = defaultDate;

            AddLine();
            AddLine();

            if (ledgers.Count < 2)
            {
                ErrorMessage = "Create at least two ledgers before posting a voucher.";
            }

            OnPropertyChanged(nameof(HasLedgers));
            Recalculate();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Voucher entry could not be prepared: {ex.Message}";
        }
    }

    [RelayCommand]
    private void AddLine()
    {
        var editor = new VoucherLineEditor();
        editor.PropertyChanged += OnLineChanged;

        if (LedgerOptions.Count > 0)
        {
            editor.SelectedLedger = LedgerOptions[0];
        }

        Lines.Add(editor);
        Recalculate();
    }

    [RelayCommand]
    private void RemoveLine(VoucherLineEditor? editor)
    {
        if (editor is null)
        {
            return;
        }

        editor.PropertyChanged -= OnLineChanged;
        Lines.Remove(editor);
        Recalculate();
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;

        if (VoucherDate is not { } dateValue)
        {
            ErrorMessage = "Voucher date is required.";
            return;
        }

        if (Lines.Count < 2)
        {
            ErrorMessage = "A voucher needs at least two lines.";
            return;
        }

        var requests = new List<VoucherLineRequest>();
        for (var index = 0; index < Lines.Count; index++)
        {
            var line = Lines[index];
            var number = index + 1;

            if (line.SelectedLedger is not { } ledger)
            {
                ErrorMessage = $"Select a ledger on line {number}.";
                return;
            }

            if (!TryParseAmount(line.DebitText, out var debit)
                || !TryParseAmount(line.CreditText, out var credit))
            {
                ErrorMessage = $"Line {number}: enter amounts as numbers with at most two decimal places.";
                return;
            }

            if (debit > 0 && credit > 0)
            {
                ErrorMessage = $"Line {number} cannot carry both a debit and a credit amount.";
                return;
            }

            if (debit == 0 && credit == 0)
            {
                ErrorMessage = $"Line {number} needs a debit or a credit amount.";
                return;
            }

            requests.Add(new VoucherLineRequest(ledger.Id, debit, credit));
        }

        if (!IsBalanced)
        {
            ErrorMessage = "The voucher is not balanced. Total debit must equal total credit.";
            return;
        }

        IsSaving = true;
        try
        {
            var request = new CreateVoucherRequest
            {
                CompanyId = CompanyId,
                VoucherType = SelectedVoucherType?.Value ?? VoucherType.Payment,
                Date = DateOnly.FromDateTime(dateValue),
                Narration = Narration,
                Lines = requests,
            };

            await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IVoucherService>()
                        .CreateAsync(request, cancellationToken));

            CloseRequested?.Invoke(this, true);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            var details = ex;
            while (details.InnerException is not null)
            {
                details = details.InnerException;
            }

            ErrorMessage = $"The voucher could not be posted: {details.Message}";
        }
        finally
        {
            IsSaving = false;
        }
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);

    private void OnLineChanged(object? sender, PropertyChangedEventArgs e) => Recalculate();

    private void Recalculate()
    {
        decimal debit = 0;
        decimal credit = 0;
        var entered = 0;

        foreach (var line in Lines)
        {
            TryParseAmount(line.DebitText, out var lineDebit);
            TryParseAmount(line.CreditText, out var lineCredit);

            debit += lineDebit;
            credit += lineCredit;

            if (lineDebit > 0 || lineCredit > 0)
            {
                entered++;
            }
        }

        TotalDebitDisplay = debit.ToString("N2", CultureInfo.CurrentCulture);
        TotalCreditDisplay = credit.ToString("N2", CultureInfo.CurrentCulture);
        IsBalanced = entered >= 2 && debit > 0 && debit == credit;
        BalanceStatus = IsBalanced
            ? "Voucher balances"
            : debit == 0 && credit == 0
                ? "Enter the debit and credit amounts"
                : $"Difference {Math.Abs(debit - credit):N2}";
    }

    private static bool TryParseAmount(string? text, out decimal amount)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            amount = 0m;
            return true;
        }

        return decimal.TryParse(
                text,
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out amount)
            && amount >= 0
            && decimal.Round(amount, 2) == amount;
    }
}
