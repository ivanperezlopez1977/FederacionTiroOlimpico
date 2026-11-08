using FederacionTiroOlimpicoMaui.ViewModels;

namespace FederacionTiroOlimpicoMaui.Views;

public partial class GestionCompeticionesPage : ContentPage
{
    private readonly GestionCompeticionesViewModel _viewModel;

    public GestionCompeticionesPage(GestionCompeticionesViewModel viewModel)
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
