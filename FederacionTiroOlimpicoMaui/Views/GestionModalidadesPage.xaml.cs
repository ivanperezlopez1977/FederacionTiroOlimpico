using FederacionTiroOlimpicoMaui.ViewModels;

namespace FederacionTiroOlimpicoMaui.Views;

public partial class GestionModalidadesPage : ContentPage
{
    private readonly GestionModalidadesViewModel _viewModel;

    public GestionModalidadesPage(GestionModalidadesViewModel viewModel)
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
