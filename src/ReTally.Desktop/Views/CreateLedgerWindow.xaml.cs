using System.Windows;
using ReTally.Desktop.ViewModels;

namespace ReTally.Desktop.Views;

public partial class CreateLedgerWindow : Window
{
    private readonly CreateLedgerViewModel _viewModel;

    public CreateLedgerWindow(CreateLedgerViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        viewModel.CloseRequested += OnCloseRequested;
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    public Task PrepareAsync(Guid companyId) => _viewModel.LoadAsync(companyId);

    private void OnCloseRequested(object? sender, bool accepted) => DialogResult = accepted;
}
