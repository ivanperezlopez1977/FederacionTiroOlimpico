using FederacionTiroOlimpicoMaui.ViewModels;

namespace FederacionTiroOlimpicoMaui.Views;

public partial class GestionIntegrantesPage : ContentPage
{
    private readonly GestionIntegrantesViewModel _viewModel;

    public GestionIntegrantesPage(GestionIntegrantesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.PrepararAsync();
    }
}
