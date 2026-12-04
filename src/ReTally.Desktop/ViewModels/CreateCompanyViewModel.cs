using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Companies;
using ReTally.Desktop.Services;
using ReTally.Domain.Common;
using ReTally.Domain.FinancialYears;

namespace ReTally.Desktop.ViewModels;

public partial class CreateCompanyViewModel : ObservableObject
{
    private readonly ScopedExecutor _scopes;

    public CreateCompanyViewModel(ScopedExecutor scopes)
    {
        _scopes = scopes;
        BooksBeginDate = DefaultBooksBeginDate();
    }

    public event EventHandler<bool>? CloseRequested;

    public CompanyListItem? CreatedCompany { get; private set; }

    [ObservableProperty]
    private string companyName = string.Empty;

    [ObservableProperty]
    private string? mailingName;

    [ObservableProperty]
    private string? addressLine1;

    [ObservableProperty]
    private string? addressLine2;

    [ObservableProperty]
    private string? city;

    [ObservableProperty]
    private string? state;

    [ObservableProperty]
    private string? pincode;

    [ObservableProperty]
    private string? country = "India";

    [ObservableProperty]
    private string? phone;

    [ObservableProperty]
    private string? email;

    [ObservableProperty]
    private string? gstin;

    [ObservableProperty]
    private string? pan;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FinancialYearPreview))]
    private DateTime? booksBeginDate;

    [ObservableProperty]
    private string baseCurrencyCode = "INR";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? errorMessage;

    [ObservableProperty]
    private bool isSaving;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public string FinancialYearPreview
    {
        get
        {
            if (BooksBeginDate is not { } selected)
            {
                return "Select the first day of the books.";
            }

            var start = DateOnly.FromDateTime(selected);
            var end = start.AddYears(1).AddDays(-1);
            return $"{FinancialYear.BuildName(start, end)}  ·  {start:dd MMM yyyy} to {end:dd MMM yyyy}";
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(CompanyName))
        {
            ErrorMessage = "Company name is required.";
            return;
        }

        if (BooksBeginDate is not { } booksBegin)
        {
            ErrorMessage = "Books beginning date is required.";
            return;
        }

        var request = new CreateCompanyRequest
        {
            Name = CompanyName,
            MailingName = MailingName,
            AddressLine1 = AddressLine1,
            AddressLine2 = AddressLine2,
            City = City,
            State = State,
            Pincode = Pincode,
            Country = Country,
            Phone = Phone,
            Email = Email,
            Gstin = Gstin,
            Pan = Pan,
            BooksBeginDate = DateOnly.FromDateTime(booksBegin),
            BaseCurrencyCode = BaseCurrencyCode,
        };

        IsSaving = true;
        try
        {
            CreatedCompany = await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<ICompanyService>().CreateAsync(request, cancellationToken));

            CloseRequested?.Invoke(this, true);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"The company could not be created: {ex.Message}";
        }
        finally
        {
            IsSaving = false;
        }
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);

    private static DateTime DefaultBooksBeginDate()
    {
        var today = DateTime.Today;

        // Indian books usually begin on 1 April; before April the current year has not started.
        var startYear = today.Month >= 4 ? today.Year : today.Year - 1;
        return new DateTime(startYear, 4, 1);
    }
}
