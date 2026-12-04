using System.Windows;
using ReTally.Desktop.ViewModels;

namespace ReTally.Desktop.Views;

public partial class CreateAccountGroupWindow : Window
{
    private readonly CreateAccountGroupViewModel _viewModel;

    public CreateAccountGroupWindow(CreateAccountGroupViewModel viewModel)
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
