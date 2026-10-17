using FederacionTiroOlimpicoMaui.ViewModels;

namespace FederacionTiroOlimpicoMaui.Views;

public partial class PrincipalPage : ContentPage
{
    private readonly PrincipalViewModel _viewModel;

    public PrincipalPage(PrincipalViewModel viewModel)
    {
        InitializeComponent();
        System.Diagnostics.Debug.WriteLine("[Principal] Página creada");

        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.CargarMenu();
    }
}
