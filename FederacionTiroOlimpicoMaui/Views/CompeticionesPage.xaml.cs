using FederacionTiroOlimpicoMaui.ViewModels;

namespace FederacionTiroOlimpicoMaui.Views;

public partial class CompeticionesPage : ContentPage
{
    private readonly CompeticionesViewModel _viewModel;

    public CompeticionesPage(CompeticionesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.CargarAsync();
    }
}
