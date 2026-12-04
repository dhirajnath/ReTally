using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.FinancialYears;
using ReTally.Desktop.Services;
using ReTally.Domain.Common;
using ReTally.Domain.FinancialYears;

namespace ReTally.Desktop.ViewModels;

public partial class AddFinancialYearViewModel : ObservableObject
{
    private readonly ScopedExecutor _scopes;
    private Guid _companyId;

    public AddFinancialYearViewModel(ScopedExecutor scopes)
    {
        _scopes = scopes;
    }

    public event EventHandler<bool>? CloseRequested;

    public bool Saved { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeriodPreview))]
    private DateTime? startDate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeriodPreview))]
    private DateTime? endDate;

    [ObservableProperty]
    private string? yearName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? errorMessage;

    [ObservableProperty]
    private bool isSaving;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public string PeriodPreview
    {
        get
        {
            if (StartDate is not { } start || EndDate is not { } end)
            {
                return "Choose the first and last day of the year.";
            }

            var startDate = DateOnly.FromDateTime(start);
            var endDate = DateOnly.FromDateTime(end);
            if (endDate < startDate)
            {
                return "The end date is before the start date.";
            }

            var days = endDate.DayNumber - startDate.DayNumber + 1;
            return $"{FinancialYear.BuildName(startDate, endDate)}  ·  " +
                   $"{startDate:dd MMM yyyy} to {endDate:dd MMM yyyy}  ·  {days} days";
        }
    }

    /// <summary>Prepares the dialog for a company, suggesting a year that follows the last one.</summary>
    public void Configure(Guid companyId, DateOnly suggestedStart)
    {
        _companyId = companyId;

        var start = suggestedStart;
        var end = start.AddYears(1).AddDays(-1);

        StartDate = start.ToDateTime(TimeOnly.MinValue);
        EndDate = end.ToDateTime(TimeOnly.MinValue);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;

        if (StartDate is not { } start)
        {
            ErrorMessage = "Start date is required.";
            return;
        }

        if (EndDate is not { } end)
        {
            ErrorMessage = "End date is required.";
            return;
        }

        var request = new AddFinancialYearRequest
        {
            StartDate = DateOnly.FromDateTime(start),
            EndDate = DateOnly.FromDateTime(end),
            Name = YearName,
        };

        IsSaving = true;
        try
        {
            await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IFinancialYearService>()
                        .AddAsync(_companyId, request, cancellationToken));

            Saved = true;
            CloseRequested?.Invoke(this, true);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"The financial year could not be opened: {ex.Message}";
        }
        finally
        {
            IsSaving = false;
        }
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);
}
