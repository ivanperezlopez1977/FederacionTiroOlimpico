using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoMaui.Controls;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoMaui.ViewModels;
using FederacionTiroOlimpicoMaui.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Reflection;
using System.Text;

namespace FederacionTiroOlimpicoMaui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream("FederacionTiroOlimpicoMaui.appsettings.json");
        if (stream == null)
            throw new InvalidOperationException("No se encuentra appsettings.json como recurso.");

        builder.Configuration.AddJsonStream(stream);

        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        // El host cambia según desde dónde corra la app.
        //   - Windows / macOS / iOS (simulador): localhost (o 127.0.0.1) funciona tal cual.
        //   - Emulador Android: "localhost" apunta al propio emulador, no a tu PC.
        //     Android reserva 10.0.2.2 como alias de la máquina anfitriona.
        //   - Dispositivo físico (móvil real) o fuera de tu red local: ninguna de las
        //     dos funciona — necesitas la IP de tu PC en la red, o pasar a una API intermedia.

        byte[] bytesDecodificados = Convert.FromBase64String(builder.Configuration["ConnectionStrings:Password"]);
        string bd_passwd = Encoding.UTF8.GetString(bytesDecodificados);

        var host = DeviceInfo.Platform == DevicePlatform.Android ? builder.Configuration["ConnectionStrings:HostAndroid"] : builder.Configuration["Host"];
        var connectionString = $"Server={host};Port={builder.Configuration["ConnectionStrings:Port"]};Database={builder.Configuration["ConnectionStrings:Database"]};User={builder.Configuration["ConnectionStrings:User"]};Password={bd_passwd};";

        builder.Services.AddDbContext<FederacionTiroOlimpicoContexto>(options =>
            options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)),
            contextLifetime: ServiceLifetime.Transient,
            optionsLifetime: ServiceLifetime.Transient);

        // --- Servicios ---
        builder.Services.AddTransient<IAuthService, AuthService>();
        builder.Services.AddSingleton<AuthState>();
        builder.Services.AddTransient<ICompeticionesDeportistaService, CompeticionesDeportistaService>();
        builder.Services.AddTransient<ICambioPasswordService, CambioPasswordService>();
        builder.Services.AddTransient<ISolicitudAltaService, SolicitudAltaService>();
        builder.Services.AddTransient<IGestionTiradasService, GestionTiradasService>();
        builder.Services.AddTransient<IListadoCompeticionesService, ListadoCompeticionesService>();
        builder.Services.AddTransient<IGestionIntegrantesService, GestionIntegrantesService>();
        builder.Services.AddTransient<IGestionArbitrosService, GestionArbitrosService>();
        builder.Services.AddTransient<IGestionModalidadesService, GestionModalidadesService>();
        builder.Services.AddTransient<IGestionCompeticionesService, GestionCompeticionesService>();

        // --- ViewModels ---
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<PrincipalViewModel>();
        builder.Services.AddTransient<InformacionPersonalViewModel>();
        builder.Services.AddTransient<MisCompeticionesViewModel>();
        builder.Services.AddTransient<CambiarPasswordViewModel>();
        builder.Services.AddTransient<SolicitarAltaViewModel>();
        builder.Services.AddTransient<GestionTiradasViewModel>();
        builder.Services.AddTransient<CompeticionesViewModel>();
        builder.Services.AddTransient<GestionIntegrantesViewModel>();
        builder.Services.AddTransient<GestionArbitrosViewModel>();
        builder.Services.AddTransient<GestionModalidadesViewModel>();
        builder.Services.AddTransient<GestionCompeticionesViewModel>();

        // --- Views ---
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<PrincipalPage>();
        builder.Services.AddTransient<InformacionPersonalPage>();
        builder.Services.AddTransient<MisCompeticionesPage>();
        builder.Services.AddTransient<CambiarPasswordPage>();
        builder.Services.AddTransient<SolicitarAltaPage>();
        builder.Services.AddTransient<GestionTiradasPage>();
        builder.Services.AddTransient<CompeticionesPage>();
        builder.Services.AddTransient<GestionIntegrantesPage>();
        builder.Services.AddTransient<GestionArbitrosPage>();
        builder.Services.AddTransient<GestionModalidadesPage>();
        builder.Services.AddTransient<GestionCompeticionesPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        bool isNuevaMigracion = bool.Parse(builder.Configuration["Inicio:NuevaMigracion"] ?? "false");

        if (isNuevaMigracion)
        {
            builder.Configuration["Inicio:NuevaMigracion"] = "false";

            FederacionTiroOlimpicoContexto contexto = new FederacionTiroOlimpicoContexto(connectionString);
            contexto.Database.Migrate(); // aplica migraciones pendientes, crea la BD si no existe
            DbSeeder.Seed(contexto);
        }

        return builder.Build();
    }
}
