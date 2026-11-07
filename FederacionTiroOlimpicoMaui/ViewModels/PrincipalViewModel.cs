using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoModelo;
using Microsoft.Maui.Graphics;

namespace FederacionTiroOlimpicoMaui.ViewModels;

// Quién puede ver una opción. Se deduce de PerfilesPermitidos, así que al cambiar los permisos
// (los arrays Todos / CoordinadorYDirector / SoloDirector) cambia solo el color del botón.
public enum NivelAcceso { Todos, Coordinacion, Direccion }

// Colores y textos de cada nivel (único sitio donde se cambian).
public static class EstiloNivel
{
    public static Color Fondo(NivelAcceso nivel) => nivel switch
    {
        NivelAcceso.Todos => Color.FromArgb("#F2C230"),         // amarillo diana
        NivelAcceso.Coordinacion => Color.FromArgb("#2A7F8E"),  // verde azulado
        _ => Color.FromArgb("#8E3B46"),                         // granate
    };

    // Texto con contraste suficiente sobre cada fondo
    public static Color Texto(NivelAcceso nivel)
        => nivel == NivelAcceso.Todos ? Color.FromArgb("#17202A") : Colors.White;

    public static string Descripcion(NivelAcceso nivel) => nivel switch
    {
        NivelAcceso.Todos => "Todos los perfiles",
        NivelAcceso.Coordinacion => "Coordinación y dirección",
        _ => "Solo dirección",
    };
}

// Una fila de la leyenda de colores
public class LeyendaNivel
{
    public string Texto { get; init; } = string.Empty;
    public Color Color { get; init; } = Colors.Transparent;
}

// Una opción del menú principal y los perfiles que pueden verla.
public class OpcionMenu
{
    public string Titulo { get; init; } = string.Empty;
    public string Descripcion { get; init; } = string.Empty;

    // Ruta de Shell a la que navega el botón. Las pantallas están declaradas como ShellContent
    // en AppShell.xaml, así que la ruta es absoluta: "//" + el Route del ShellContent.
    public string Ruta { get; init; } = string.Empty;

    public Integrante.Perfil[] PerfilesPermitidos { get; init; } = [];

    public NivelAcceso Nivel =>
        PerfilesPermitidos.Contains(Integrante.Perfil.Deportista) ? NivelAcceso.Todos
        : PerfilesPermitidos.Contains(Integrante.Perfil.Coordinador) ? NivelAcceso.Coordinacion
        : NivelAcceso.Direccion;

    public Color ColorFondo => EstiloNivel.Fondo(Nivel);
    public Color ColorTexto => EstiloNivel.Texto(Nivel);
}

public partial class PrincipalViewModel : ObservableObject
{
    private readonly AuthState _authState;

    // ---- Quién ve qué: este es el único sitio que hay que tocar para cambiarlo ----
    // (el orden de declaración importa: los arrays van antes que el catálogo)
    private static readonly Integrante.Perfil[] Todos =
        [Integrante.Perfil.Deportista, Integrante.Perfil.Coordinador, Integrante.Perfil.Director];

    private static readonly Integrante.Perfil[] CoordinadorYDirector =
        [Integrante.Perfil.Coordinador, Integrante.Perfil.Director];

    private static readonly Integrante.Perfil[] SoloDirector =
        [Integrante.Perfil.Director];

    private static readonly OpcionMenu[] Catalogo =
    [
        new() { Titulo = "Información personal", Descripcion = "Tus datos de contacto y tu perfil", Ruta = "//informacion-personal", PerfilesPermitidos = Todos },
        new() { Titulo = "Mis competiciones", Descripcion = "Tus competiciones y tiradas", Ruta = "//competiciones-tiradas", PerfilesPermitidos = Todos },
        new() { Titulo = "Solicitar alta", Descripcion = "Apúntate a una competición abierta", Ruta = "//solicitar-alta", PerfilesPermitidos = Todos },
        new() { Titulo = "Cambiar contraseña", Descripcion = "Cambia tu contraseña de acceso", Ruta = "//cambiar-password", PerfilesPermitidos = Todos },
        new() { Titulo = "Competiciones", Descripcion = "Calendario, estado y árbitro responsable", Ruta = "//competiciones", PerfilesPermitidos = Todos },
        new() { Titulo = "Deportistas", Descripcion = "Federados con licencia de deportista", Ruta = "deportistas", PerfilesPermitidos = CoordinadorYDirector },
        new() { Titulo = "Modalidades", Descripcion = "Modalidades de tiro y sus características", Ruta = "modalidades", PerfilesPermitidos = CoordinadorYDirector },
        new() { Titulo = "Gestionar competición", Descripcion = "Árbitro, solicitudes de alta, tandas, puestos y puntuaciones", Ruta = "//gestion-tiradas", PerfilesPermitidos = CoordinadorYDirector },
        new() { Titulo = "Árbitros", Descripcion = "Nombrar árbitros, modificar sus licencias y darlos de baja", Ruta = "//gestion-arbitros", PerfilesPermitidos = CoordinadorYDirector },
        new() { Titulo = "Integrantes", Descripcion = "Buscar, dar de alta, modificar y dar de baja integrantes", Ruta = "//gestion-integrantes", PerfilesPermitidos = SoloDirector },
    ];

    [ObservableProperty]
    private string saludo = string.Empty;

    [ObservableProperty]
    private string perfilTexto = string.Empty;

    public ObservableCollection<OpcionMenu> Opciones { get; } = new();

    // Qué significa cada color; solo se muestra si hay botones de más de un nivel
    public ObservableCollection<LeyendaNivel> Leyenda { get; } = new();

    [ObservableProperty]
    private bool mostrarLeyenda;

    public PrincipalViewModel(AuthState authState)
    {
        _authState = authState;

        // Shell crea la página al navegar a ella, es decir, después del login, así que
        // el usuario ya está en AuthState. Cargar aquí evita depender de OnAppearing.
        CargarMenu();
    }

    // Se llama desde OnAppearing: la página puede reutilizarse tras un cierre de
    // sesión + nuevo login con otro usuario, así que el menú se reconstruye cada vez.
    public void CargarMenu()
    {
        Opciones.Clear();

        var integrante = _authState.IntegranteActual;
        if (integrante is null)
        {
            System.Diagnostics.Debug.WriteLine("[Menú] AuthState no tiene ningún usuario: no se carga el menú.");
            Saludo = string.Empty;
            PerfilTexto = string.Empty;
            Leyenda.Clear();
            MostrarLeyenda = false;
            return;
        }

        Saludo = $"Hola, {integrante.Nombre} {integrante.Apellidos}";
        PerfilTexto = $"Perfil: {integrante.PerfilUsuario}";

        foreach (var opcion in Catalogo.Where(o => o.PerfilesPermitidos.Contains(integrante.PerfilUsuario)))
        {
            Opciones.Add(opcion);
        }

        Leyenda.Clear();
        var niveles = Opciones.Select(o => o.Nivel).Distinct().OrderBy(n => n).ToList();
        if (niveles.Count > 1)
        {
            foreach (var nivel in niveles)
                Leyenda.Add(new LeyendaNivel { Texto = EstiloNivel.Descripcion(nivel), Color = EstiloNivel.Fondo(nivel) });
        }
        MostrarLeyenda = Leyenda.Count > 0;

        // Traza temporal (ventana Salida de Visual Studio); quítala cuando el menú funcione.
        System.Diagnostics.Debug.WriteLine($"[Menú] Usuario '{integrante.Usuario}', perfil {integrante.PerfilUsuario}: {Opciones.Count} opciones.");
    }

    [RelayCommand]
    private async Task AbrirOpcionAsync(OpcionMenu? opcion)
    {
        if (opcion is null) return;

        try
        {
            await Shell.Current.GoToAsync(opcion.Ruta);
        }
        catch (Exception ex)
        {
            // Antes se capturaba solo ArgumentException y siempre se decía "no disponible", lo que
            // ocultaba la causa real. Ahora se muestra la excepción (y va completa a la ventana Salida).
            // Si la ruta no está registrada, el mensaje de Shell lo dice ("unable to figure out route...").
            System.Diagnostics.Debug.WriteLine($"[Menú] Error al abrir '{opcion.Ruta}': {ex}");
            await Shell.Current.DisplayAlertAsync(opcion.Titulo,
                $"No se ha podido abrir la pantalla.\n{ex.GetType().Name}: {ex.Message}", "Aceptar");
        }
    }

    [RelayCommand]
    private async Task CerrarSesionAsync()
    {
        _authState.CerrarSesion();
        Opciones.Clear();
        Leyenda.Clear();
        MostrarLeyenda = false;
        await Shell.Current.GoToAsync("//login");
    }
}
