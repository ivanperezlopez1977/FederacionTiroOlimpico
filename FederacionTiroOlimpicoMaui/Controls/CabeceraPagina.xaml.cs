namespace FederacionTiroOlimpicoMaui.Controls;

public partial class CabeceraPagina : ContentView
{
    public static readonly BindableProperty TituloProperty =
        BindableProperty.Create(nameof(Titulo), typeof(string), typeof(CabeceraPagina), string.Empty);

    public static readonly BindableProperty EtiquetaProperty =
        BindableProperty.Create(nameof(Etiqueta), typeof(string), typeof(CabeceraPagina), string.Empty);

    public static readonly BindableProperty MostrarVolverProperty =
        BindableProperty.Create(nameof(MostrarVolver), typeof(bool), typeof(CabeceraPagina), false);

    public static readonly BindableProperty MostrarLogoProperty =
        BindableProperty.Create(nameof(MostrarLogo), typeof(bool), typeof(CabeceraPagina), false);

    // true = muestra el logotipo encima del título
    public bool MostrarLogo
    {
        get => (bool)GetValue(MostrarLogoProperty);
        set => SetValue(MostrarLogoProperty, value);
    }

    // true = muestra el botón "Volver" en la cabecera
    public bool MostrarVolver
    {
        get => (bool)GetValue(MostrarVolverProperty);
        set => SetValue(MostrarVolverProperty, value);
    }

    public string Titulo
    {
        get => (string)GetValue(TituloProperty);
        set => SetValue(TituloProperty, value);
    }

    public string Etiqueta
    {
        get => (string)GetValue(EtiquetaProperty);
        set => SetValue(EtiquetaProperty, value);
    }

    public CabeceraPagina() => InitializeComponent();

    private async void OnVolverClicked(object? sender, EventArgs e)
    {
        try
        {
            var pila = Shell.Current.Navigation.NavigationStack.Count;
            System.Diagnostics.Debug.WriteLine($"[Volver] Páginas en la pila: {pila}");

            if (pila > 1)
                await Shell.Current.Navigation.PopAsync();   // vuelve a la pantalla anterior
            else
                await Shell.Current.GoToAsync("//principal"); // sin historial: al menú principal
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Volver] {ex}");
            await Shell.Current.DisplayAlertAsync("Volver", $"{ex.GetType().Name}: {ex.Message}", "Aceptar");
        }
    }
}
