using FederacionTiroOlimpicoMaui.ViewModels;

namespace FederacionTiroOlimpicoMaui.Views;

public partial class InformacionPersonalPage : ContentPage
{
    private readonly InformacionPersonalViewModel _viewModel;

    public InformacionPersonalPage(InformacionPersonalViewModel viewModel)
	{
		InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Cargar();
    }
}
