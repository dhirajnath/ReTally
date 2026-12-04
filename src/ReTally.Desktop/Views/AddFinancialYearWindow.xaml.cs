using System.Windows;
using ReTally.Desktop.ViewModels;

namespace ReTally.Desktop.Views;

public partial class AddFinancialYearWindow : Window
{
    private readonly AddFinancialYearViewModel _viewModel;

    public AddFinancialYearWindow(AddFinancialYearViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        viewModel.CloseRequested += OnCloseRequested;
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    public void Configure(Guid companyId, DateOnly suggestedStart)
        => _viewModel.Configure(companyId, suggestedStart);

    private void OnCloseRequested(object? sender, bool accepted) => DialogResult = accepted;
}
