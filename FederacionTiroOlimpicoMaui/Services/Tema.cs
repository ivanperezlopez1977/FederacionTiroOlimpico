using System.Text.Json;

namespace FederacionTiroOlimpicoMaui.Services;

// Tema claro / oscuro de toda la aplicación.
//
//  - Valor inicial: appsettings.json → "Apariencia": { "Tema": "Claro" | "Oscuro" | "Sistema" }
//  - Valor elegido por el usuario: se guarda en Preferences (almacén propio de la app en cada
//    dispositivo). appsettings.json va empaquetado dentro de la aplicación y es de solo lectura
//    en ejecución, por eso la elección del usuario no se puede escribir ahí.
public static class Tema
{
    private const string Clave = "tema_aplicacion";   // "Claro" | "Oscuro" | "Sistema"

    public static bool EsOscuro => Application.Current?.RequestedTheme == AppTheme.Dark;

    // Tema con el que arranca la app: la última elección del usuario o, si no hay, la de appsettings.json
    public static AppTheme Cargar()
    {
        var valor = Preferences.ContainsKey(Clave)
            ? Preferences.Get(Clave, "Sistema")
            : LeerPredeterminado();

        return Convertir(valor);
    }

    // Cambia de claro a oscuro (y viceversa) y recuerda la elección
    public static void Alternar()
    {
        var nuevo = EsOscuro ? AppTheme.Light : AppTheme.Dark;

        if (Application.Current is { } app)
            app.UserAppTheme = nuevo;

        Preferences.Set(Clave, nuevo == AppTheme.Dark ? "Oscuro" : "Claro");
    }

    private static AppTheme Convertir(string? valor) => valor?.Trim().ToLowerInvariant() switch
    {
        "oscuro" or "dark" => AppTheme.Dark,
        "claro" or "light" => AppTheme.Light,
        _ => AppTheme.Unspecified   // sigue el tema del sistema
    };

    private static string LeerPredeterminado()
    {
        try
        {
            using var stream = FileSystem.OpenAppPackageFileAsync("appsettings.json").GetAwaiter().GetResult();
            using var doc = JsonDocument.Parse(stream);

            if (doc.RootElement.TryGetProperty("Apariencia", out var apariencia)
                && apariencia.TryGetProperty("Tema", out var tema))
                return tema.GetString() ?? "Sistema";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Tema] No se pudo leer appsettings.json: {ex.Message}");
        }

        return "Sistema";
    }
}
