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

    // Ruta de Shell a la que navega el botón (se registra con Routing.RegisterRoute
    // o como ShellContent cuando exista la pantalla).
    public string Ruta { get; init; } = string.Empty;

    public Integrante.Perfil[] PerfilesPermitidos { get; init; } = [];
}

public partial class PrincipalViewModel : ObservableObject
{
    private readonly AuthState _authState;

    // ---- Quién ve qué: este es el único sitio que hay que tocar para cambiarlo ----
    // (el orden de declaración importa: los arrays van antes que el catálogo)
    private static readonly Integrante.Perfil[] Todos =
        [Integrante.Perfil.Consulta, Integrante.Perfil.Coordinador, Integrante.Perfil.Administrador];

    private static readonly Integrante.Perfil[] CoordinadorYAdmin =
        [Integrante.Perfil.Coordinador, Integrante.Perfil.Administrador];

    private static readonly Integrante.Perfil[] SoloAdmin =
        [Integrante.Perfil.Administrador];

    private static readonly OpcionMenu[] Catalogo =
    [
        new() { Titulo = "Competiciones", Descripcion = "Calendario, estado y árbitro responsable", Ruta = "competiciones", PerfilesPermitidos = Todos },
        new() { Titulo = "Deportistas", Descripcion = "Federados con licencia de deportista", Ruta = "deportistas", PerfilesPermitidos = Todos },
        new() { Titulo = "Modalidades", Descripcion = "Modalidades de tiro y sus características", Ruta = "modalidades", PerfilesPermitidos = Todos },
        new() { Titulo = "Tiradas", Descripcion = "Tandas, puestos y puntuaciones", Ruta = "tiradas", PerfilesPermitidos = CoordinadorYAdmin },
        new() { Titulo = "Árbitros", Descripcion = "Árbitros y sus licencias", Ruta = "arbitros", PerfilesPermitidos = CoordinadorYAdmin },
        new() { Titulo = "Integrantes", Descripcion = "Altas, bajas y usuarios de la aplicación", Ruta = "integrantes", PerfilesPermitidos = SoloAdmin },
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
        catch (ArgumentException)
        {
            // Shell lanza ArgumentException si la ruta no está registrada todavía.
            await Shell.Current.DisplayAlert(opcion.Titulo, "Esta pantalla todavía no está disponible.", "Aceptar");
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
