using FederacionTiroOlimpicoMaui.ViewModels;

namespace FederacionTiroOlimpicoMaui.Views;

public partial class GestionArbitrosPage : ContentPage
{
    private readonly GestionArbitrosViewModel _viewModel;

    public GestionArbitrosPage(GestionArbitrosViewModel viewModel)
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
