using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.ViewModels;

// Una opción del menú principal y los perfiles que pueden verla.
public class OpcionMenu
{
    public string Titulo { get; init; } = string.Empty;
    public string Descripcion { get; init; } = string.Empty;

    // Ruta de Shell a la que navega el botón. Las pantallas están declaradas como ShellContent
    // en AppShell.xaml, así que la ruta es absoluta: "//" + el Route del ShellContent.
    public string Ruta { get; init; } = string.Empty;

    public Integrante.Perfil[] PerfilesPermitidos { get; init; } = [];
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
        new() { Titulo = "Árbitros", Descripcion = "Árbitros y sus licencias", Ruta = "arbitros", PerfilesPermitidos = CoordinadorYDirector },
        new() { Titulo = "Integrantes", Descripcion = "Altas, bajas y usuarios de la aplicación", Ruta = "integrantes", PerfilesPermitidos = SoloDirector },
    ];

    [ObservableProperty]
    private string saludo = string.Empty;

    [ObservableProperty]
    private string perfilTexto = string.Empty;

    public ObservableCollection<OpcionMenu> Opciones { get; } = new();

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
            return;
        }

        Saludo = $"Hola, {integrante.Nombre} {integrante.Apellidos}";
        PerfilTexto = $"Perfil: {integrante.PerfilUsuario}";

        foreach (var opcion in Catalogo.Where(o => o.PerfilesPermitidos.Contains(integrante.PerfilUsuario)))
        {
            Opciones.Add(opcion);
        }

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
            await Shell.Current.DisplayAlert(opcion.Titulo,
                $"No se ha podido abrir la pantalla.\n{ex.GetType().Name}: {ex.Message}", "Aceptar");
        }
    }

    [RelayCommand]
    private async Task CerrarSesionAsync()
    {
        _authState.CerrarSesion();
        Opciones.Clear();
        await Shell.Current.GoToAsync("//login");
    }
}
