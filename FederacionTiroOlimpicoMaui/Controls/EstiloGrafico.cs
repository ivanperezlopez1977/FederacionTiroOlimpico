using Microsoft.Maui.Graphics;

namespace FederacionTiroOlimpicoMaui.Controls;

// Colores y utilidades compartidos por los gráficos dibujados en canvas
internal static class EstiloGrafico
{
    // Comprobados (luminosidad, saturación y contraste) sobre la ficha clara y la oscura
    private static readonly Color SerieClaro = Color.FromArgb("#0B869F");
    private static readonly Color SerieOscuro = Color.FromArgb("#2A9AAF");

    public static bool Oscuro => Application.Current?.RequestedTheme == AppTheme.Dark;

    public static Color Serie => Oscuro ? SerieOscuro : SerieClaro;
    public static Color Tinta => Recurso(Oscuro ? "FedTintaOscuro" : "FedTintaClaro");
    public static Color Apagado => Recurso(Oscuro ? "FedEtiquetaOscuro" : "FedEtiquetaClaro");
    public static Color Linea => Recurso(Oscuro ? "FedLineaOscuro" : "FedLineaClaro");
    public static Color Ficha => Recurso(Oscuro ? "FedFichaOscuro" : "FedFichaClaro");

    // El canvas no pone puntos suspensivos en todas las plataformas: se recorta según el ancho medio de un carácter
    public static string Recortar(string texto, float ancho, float tamano = 14)
    {
        var caben = Math.Max(4, (int)(ancho / (tamano * 0.56f)));
        return texto.Length <= caben ? texto : texto[..(caben - 1)] + "…";
    }

    // Redibuja el gráfico cuando cambia el tema mientras está en pantalla
    public static void SeguirTema(GraphicsView vista)
    {
        void Cambio(object? s, AppThemeChangedEventArgs e) => MainThread.BeginInvokeOnMainThread(vista.Invalidate);

        vista.Loaded += (_, _) =>
        {
            if (Application.Current is { } app) app.RequestedThemeChanged += Cambio;
            vista.Invalidate();
        };
        vista.Unloaded += (_, _) =>
        {
            if (Application.Current is { } app) app.RequestedThemeChanged -= Cambio;
        };
    }

    private static Color Recurso(string clave)
        => Application.Current?.Resources.TryGetValue(clave, out var valor) == true && valor is Color color
            ? color
            : Colors.Gray;
}
