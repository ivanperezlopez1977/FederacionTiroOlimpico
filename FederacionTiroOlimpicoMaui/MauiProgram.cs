using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoMaui.ViewModels;
using FederacionTiroOlimpicoMaui.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Reflection;

namespace FederacionTiroOlimpicoMaui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(
            "FederacionTiroOlimpicoMaui.appsettings.json");
        if (stream == null)
            throw new InvalidOperationException(
                "No se encuentra appsettings.json como recurso.");
        
        builder.Configuration.AddJsonStream(stream);

        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        // --- Conexión a MySQL en Docker (contenedor MySql_Federacion, puerto 3306) ---
        // Reutiliza tu FederacionTiroOlimpicoContexto real (del proyecto
        // FederacionTiroOlimpicoEntity) en vez de duplicar el mapeo EF Core aquí.
        // Al registrar las opciones vía DI, tu comprobación "if (!optionsBuilder.IsConfigured)"
        // hace que el bloque con la cadena hardcodeada (127.0.0.1/1234) se ignore solo.
        //
        // IMPORTANTE: el host cambia según desde dónde corra la app.
        //   - Windows / macOS / iOS (simulador): localhost (o 127.0.0.1) funciona tal cual.
        //   - Emulador Android: "localhost" apunta al propio emulador, no a tu PC.
        //     Android reserva 10.0.2.2 como alias de la máquina anfitriona.
        //   - Dispositivo físico (móvil real) o fuera de tu red local: ninguna de las
        //     dos funciona — necesitas la IP de tu PC en la red, o pasar a una API intermedia.
        
        var host = DeviceInfo.Platform == DevicePlatform.Android ? builder.Configuration["ConnectionStrings:HostAndroid"] : builder.Configuration["Host"];
        var connectionString = $"Server={host};Port={builder.Configuration["ConnectionStrings:Port"]};Database={builder.Configuration["ConnectionStrings:Database"]};User={builder.Configuration["ConnectionStrings:User"]};Password={builder.Configuration["ConnectionStrings:Password"]};";
        // Transient: evita el problema de un servicio de larga vida (Singleton)
        // dependiendo de un DbContext de corta vida (Scoped por defecto). En MAUI,
        // sin scope por request como en una API, Transient es lo más seguro.
        builder.Services.AddDbContext<FederacionTiroOlimpicoContexto>(options =>
            options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)),
            contextLifetime: ServiceLifetime.Transient,
            optionsLifetime: ServiceLifetime.Transient);

        // --- Servicios ---
        builder.Services.AddTransient<IAuthService, AuthService>();
        builder.Services.AddSingleton<AuthState>(); // AuthState sí es Singleton: guarda la sesión activa

        // --- ViewModels: Transient para que cada navegación tenga estado limpio ---
        builder.Services.AddTransient<LoginViewModel>();

        // --- Views ---
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<PrincipalPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
