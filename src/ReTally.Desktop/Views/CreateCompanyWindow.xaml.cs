using System.Windows;
using ReTally.Application.Companies;
using ReTally.Desktop.ViewModels;

namespace ReTally.Desktop.Views;

public partial class CreateCompanyWindow : Window
{
    private readonly CreateCompanyViewModel _viewModel;

    public CreateCompanyWindow(CreateCompanyViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        viewModel.CloseRequested += OnCloseRequested;
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    public CompanyListItem? CreatedCompany { get; private set; }

    private void OnCloseRequested(object? sender, bool accepted)
    {
        if (accepted)
        {
            CreatedCompany = _viewModel.CreatedCompany;
        }

        DialogResult = accepted;
    }
}
