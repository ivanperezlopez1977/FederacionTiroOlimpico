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

    // El director puede acceder a todo y hacer modificaciones sobre todos los campos
    private static readonly Integrante.Perfil[] Director =
        [Integrante.Perfil.Director, Integrante.Perfil.Coordinador, Integrante.Perfil.Deportista, Integrante.Perfil.Administrador];

    // El coordinador puede acceder a las competiciones y tiradas para dar altas y modificar, y a los datos de los deportistas, pero no puede modificarlos
    private static readonly Integrante.Perfil[] Coordinador=
        [Integrante.Perfil.Coordinador];

    // El depoportista solo puede acceder a sus datos y consultar los de las competiciones, modalidades y tiradas.
    private static readonly Integrante.Perfil[] Deportista =
        [Integrante.Perfil.Deportista];

    // El administrador puede dar de alta a otros usuarios y cambiar sus perfiles, pero no puede modificar los datos de competiciones, tiradas ni deportistas aunque si inscribirlos dandolos de alta en tiradas.
    private static readonly Integrante.Perfil[] Administrador =
        [Integrante.Perfil.Administrador];

    private static readonly OpcionMenu[] Catalogo =
    [
        new() { Titulo = "Información personal",
            Descripcion = "Datos personales y de contacto",
            Ruta = "//informacion-personal",
            PerfilesPermitidos = Deportista },
        new() { Titulo = "Coordinador", 
            Descripcion = "Alta de competiciones y puntuación de tiradas para desportistas", 
            Ruta = "//competiciones", 
            PerfilesPermitidos = Coordinador }
    ];

    [ObservableProperty]
    private string saludo = string.Empty;

    [ObservableProperty]
    private string perfilTexto = string.Empty;

    public ObservableCollection<OpcionMenu> Opciones { get; } = new();

    public PrincipalViewModel(AuthState authState)
    {
        _authState = authState;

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
