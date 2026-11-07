using FederacionTiroOlimpicoMaui.Services;

namespace FederacionTiroOlimpicoMaui.Controls;

public partial class BotonTema : ContentView
{
    public BotonTema()
    {
        InitializeComponent();
        ActualizarIcono();

        // Mientras la página está en pantalla, el icono sigue al tema (también si lo cambia el sistema)
        Loaded += (_, _) =>
        {
            if (Application.Current is { } app) app.RequestedThemeChanged += OnTemaCambiado;
            ActualizarIcono();
        };
        Unloaded += (_, _) =>
        {
            if (Application.Current is { } app) app.RequestedThemeChanged -= OnTemaCambiado;
        };
    }

    private void OnClicked(object? sender, EventArgs e)
    {
        Tema.Alternar();
        ActualizarIcono();
    }

    private void OnTemaCambiado(object? sender, AppThemeChangedEventArgs e)
        => MainThread.BeginInvokeOnMainThread(ActualizarIcono);

    // Muestra la acción que se hará al pulsar: en tema oscuro, el sol; en claro, la luna
    private void ActualizarIcono()
    {
        var oscuro = Tema.EsOscuro;
        Boton.Text = oscuro ? "☀️" : "🌙";
        SemanticProperties.SetDescription(Boton, oscuro ? "Cambiar a tema claro" : "Cambiar a tema oscuro");
    }
}
