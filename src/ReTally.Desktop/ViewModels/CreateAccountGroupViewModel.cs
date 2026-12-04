using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Accounting;
using ReTally.Desktop.Services;
using ReTally.Domain.Accounting;
using ReTally.Domain.Common;

namespace ReTally.Desktop.ViewModels;

public sealed record AccountGroupOption(Guid? Id, string Display, AccountClassification? Classification);

public sealed record ClassificationOption(AccountClassification Value, string Display);

public partial class CreateAccountGroupViewModel : ObservableObject
{
    private readonly ScopedExecutor _scopes;

    public CreateAccountGroupViewModel(ScopedExecutor scopes)
    {
        _scopes = scopes;
    }

    public event EventHandler<bool>? CloseRequested;

    public ObservableCollection<AccountGroupOption> ParentOptions { get; } = [];

    public IReadOnlyList<ClassificationOption> ClassificationOptions { get; } =
    [
        new(AccountClassification.Asset, "Asset"),
        new(AccountClassification.Liability, "Liability"),
        new(AccountClassification.Equity, "Equity"),
        new(AccountClassification.Income, "Income"),
        new(AccountClassification.Expense, "Expense"),
    ];

    [ObservableProperty]
    private Guid companyId;

    [ObservableProperty]
    private string groupName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPrimaryGroup))]
    private AccountGroupOption? selectedParent;

    [ObservableProperty]
    private ClassificationOption? selectedClassification;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? errorMessage;

    [ObservableProperty]
    private bool isSaving;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool IsPrimaryGroup => SelectedParent?.Id is null;

    public async Task LoadAsync(Guid companyId)
    {
        CompanyId = companyId;
        SelectedClassification = ClassificationOptions[0];

        try
        {
            var groups = await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IAccountingService>()
                        .ListGroupsAsync(companyId, cancellationToken));

            ParentOptions.Clear();
            ParentOptions.Add(new AccountGroupOption(null, "None - this is a primary group", null));
            foreach (var group in groups)
            {
                ParentOptions.Add(new AccountGroupOption(
                    group.Id,
                    $"{group.HierarchyPath}  ({group.ClassificationDisplay})",
                    null));
            }

            SelectedParent = ParentOptions[0];
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Account groups could not be loaded: {ex.Message}";
        }
    }

    partial void OnSelectedParentChanged(AccountGroupOption? value)
    {
        // Sub-groups inherit their parent's classification, so the choice is hidden.
        if (value?.Id is not null)
        {
            SelectedClassification = null;
        }
        else
        {
            SelectedClassification ??= ClassificationOptions[0];
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(GroupName))
        {
            ErrorMessage = "Account group name is required.";
            return;
        }

        IsSaving = true;
        try
        {
            var request = new CreateAccountGroupRequest(
                CompanyId,
                GroupName,
                SelectedParent?.Id,
                SelectedParent?.Id is null ? SelectedClassification?.Value : null);

            await _scopes.RunAsync(
                (provider, cancellationToken) =>
                    provider.GetRequiredService<IAccountingService>()
                        .CreateGroupAsync(request, cancellationToken));

            CloseRequested?.Invoke(this, true);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"The account group could not be created: {ex.Message}";
        }
        finally
        {
            IsSaving = false;
        }
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);
}
