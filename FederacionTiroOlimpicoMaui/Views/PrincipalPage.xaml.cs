using FederacionTiroOlimpicoMaui.ViewModels;

namespace FederacionTiroOlimpicoMaui.Views;

public partial class PrincipalPage : ContentPage
{
    private readonly PrincipalViewModel _viewModel;

    public PrincipalPage(PrincipalViewModel viewModel)
    {
        InitializeComponent();

        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.CargarMenu();
    }
}
