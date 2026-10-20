using FederacionTiroOlimpicoMaui.ViewModels;

namespace FederacionTiroOlimpicoMaui.Views;

public partial class CambiarPasswordPage : ContentPage
{
    private readonly CambiarPasswordViewModel _viewModel;

    public CambiarPasswordPage(CambiarPasswordViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Limpiar();
    }
}
