using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoModelo;
using System.Collections.ObjectModel;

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
    private static readonly Integrante.Perfil[] Todos =
        [Integrante.Perfil.Director, Integrante.Perfil.Coordinador, Integrante.Perfil.Deportista];

    // El coordinador puede acceder a las competiciones y tiradas para dar altas y modificar, y a los datos de los deportistas, pero no puede modificarlos
    private static readonly Integrante.Perfil[] Coordinador =
        [Integrante.Perfil.Coordinador, Integrante.Perfil.Director];

    // El depoportista solo puede acceder a sus datos y consultar los de las competiciones, modalidades y tiradas.
    private static readonly Integrante.Perfil[] Deportista =
        [Integrante.Perfil.Deportista];

    private static readonly OpcionMenu[] Catalogo =
    [
        new() { Titulo = "Mi información personal",
            Descripcion = "Datos personales y de contacto",
            Ruta = "//informacion-personal",
            PerfilesPermitidos = Todos },
        new () { Titulo = "Competiciones",
            Descripcion = "Consulta de competiciones, modalidades y tiradas",
            Ruta = "//competiciones-tiradas",
            PerfilesPermitidos = Todos },
        new() { Titulo = "Cambiar contraseña",
            Descripcion = "Cambiar mi contraseña",
            Ruta = "//cambiar-password",
            PerfilesPermitidos = Todos },
        new() { Titulo = "Solicitar alta en tirada",
            Descripcion = "Solicitar alta como deportista",
            Ruta = "//solicitar-alta",
            PerfilesPermitidos = Todos },

        new() { Titulo = "Coordinador",
            Descripcion = "Alta de competiciones y puntuación de tiradas para desportistas",
            Ruta = "//competiciones",
            PerfilesPermitidos = Coordinador },
        new () { Titulo = "Gestión de tiradas",
            Descripcion = "Alta de tiradas y puntuación de tiradas para deportistas",
            Ruta = "//gestion-tiradas",
            PerfilesPermitidos = Coordinador },

        new() { Titulo = "Director",
            Descripcion = "Gestión de competiciones, modalidades y tiradas. Alta de nuevos deportistas",
            Ruta = "//gestion",
            PerfilesPermitidos = Todos }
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
    }

    [RelayCommand]
    private async Task AbrirOpcionAsync(OpcionMenu? opcion)
    {
        if (opcion is null)
            return;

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
