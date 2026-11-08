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

    public static string Titulo(NivelAcceso nivel) => nivel switch
    {
        NivelAcceso.Todos => "Deportistas",
        NivelAcceso.Coordinacion => "Coordinación",
        _ => "Dirección",
    };

    // Panel que se muestra desplegado al abrir el menú (cámbialo aquí si quieres otro)
    public static bool ExpandidoPorDefecto(NivelAcceso nivel) => nivel == NivelAcceso.Todos;

    public static string Descripcion(NivelAcceso nivel) => nivel switch
    {
        NivelAcceso.Todos => "Todos los perfiles",
        NivelAcceso.Coordinacion => "Coordinación y dirección",
        _ => "Solo dirección",
    };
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

// Un botón del menú ya preparado para la pantalla: lleva su propio comando
// (un RelativeSource dentro de un BindableLayout provoca NullReferenceException).
public class BotonMenu
{
    public string Titulo { get; }
    public string Descripcion { get; }
    public Color ColorFondo { get; }
    public Color ColorTexto { get; }
    public IRelayCommand AbrirCommand { get; }

    public BotonMenu(OpcionMenu opcion, Func<OpcionMenu, Task> abrir)
    {
        Titulo = opcion.Titulo;
        Descripcion = opcion.Descripcion;
        ColorFondo = opcion.ColorFondo;
        ColorTexto = opcion.ColorTexto;
        AbrirCommand = new AsyncRelayCommand(() => abrir(opcion));
    }
}

// Dos botones por fila (si el grupo tiene un número impar, la fila final lleva uno solo)
public class FilaBotones
{
    public BotonMenu Izquierda { get; }
    public BotonMenu? Derecha { get; }
    public bool TieneDerecha => Derecha is not null;

    public FilaBotones(BotonMenu izquierda, BotonMenu? derecha)
    {
        Izquierda = izquierda;
        Derecha = derecha;
    }
}

// Panel colapsable del menú: agrupa las opciones por nivel de acceso (mismo color que sus botones)
public partial class GrupoMenu : ObservableObject
{
    public NivelAcceso Nivel { get; }
    public string Titulo { get; }
    public string Descripcion { get; }
    public Color Color { get; }
    public IReadOnlyList<FilaBotones> Filas { get; }
    public IRelayCommand AlternarCommand { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Flecha))]
    private bool expandido;

    public string Flecha => Expandido ? "▾" : "▸";

    public GrupoMenu(NivelAcceso nivel, string titulo, string descripcion, Color color,
                     IReadOnlyList<FilaBotones> filas, bool expandido, Action<GrupoMenu> alAlternar)
    {
        Nivel = nivel;
        Titulo = titulo;
        Descripcion = descripcion;
        Color = color;
        Filas = filas;
        this.expandido = expandido;
        AlternarCommand = new RelayCommand(() =>
        {
            Expandido = !Expandido;
            alAlternar(this);
        });
    }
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
        new() { Titulo = "Solicitar alta competición", Descripcion = "Apúntate a una competición abierta", Ruta = "//solicitar-alta", PerfilesPermitidos = Todos },
        new() { Titulo = "Cambiar contraseña", Descripcion = "Cambia tu contraseña de acceso", Ruta = "//cambiar-password", PerfilesPermitidos = Todos },
        new() { Titulo = "Competiciones", Descripcion = "Calendario, estado y árbitro responsable", Ruta = "//competiciones", PerfilesPermitidos = Todos },
        new() { Titulo = "Modalidades", Descripcion = "Crear, modificar y eliminar modalidades de tiro", Ruta = "//gestion-modalidades", PerfilesPermitidos = SoloDirector },
        new() { Titulo = "Administrar competiciones", Descripcion = "Crear, modificar, cambiar el estado e inscribir deportistas", Ruta = "//gestion-competiciones", PerfilesPermitidos = CoordinadorYDirector },
        new() { Titulo = "Gestionar competición", Descripcion = "Árbitro, solicitudes de alta, tandas, puestos y puntuaciones", Ruta = "//gestion-tiradas", PerfilesPermitidos = CoordinadorYDirector },
        new() { Titulo = "Árbitros", Descripcion = "Nombrar árbitros, modificar sus licencias y darlos de baja", Ruta = "//gestion-arbitros", PerfilesPermitidos = CoordinadorYDirector },
        new() { Titulo = "Integrantes", Descripcion = "Buscar, dar de alta, modificar y dar de baja integrantes", Ruta = "//gestion-integrantes", PerfilesPermitidos = SoloDirector },
    ];

    [ObservableProperty]
    private string saludo = string.Empty;

    [ObservableProperty]
    private string perfilTexto = string.Empty;

    // Paneles colapsables del menú (solo los que tienen opciones para el perfil actual)
    public ObservableCollection<GrupoMenu> Grupos { get; } = new();

    [ObservableProperty]
    private bool sinOpciones;

    // Recuerda qué paneles ha abierto o cerrado el usuario mientras la app está abierta
    private readonly Dictionary<NivelAcceso, bool> _estadoPaneles = new();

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
        Grupos.Clear();

        var integrante = _authState.IntegranteActual;
        if (integrante is null)
        {
            System.Diagnostics.Debug.WriteLine("[Menú] AuthState no tiene ningún usuario: no se carga el menú.");
            Saludo = string.Empty;
            PerfilTexto = string.Empty;
            SinOpciones = true;
            return;
        }

        Saludo = $"Hola, {integrante.Nombre} {integrante.Apellidos}";
        PerfilTexto = $"Perfil: {integrante.PerfilUsuario}";

        var visibles = Catalogo.Where(o => o.PerfilesPermitidos.Contains(integrante.PerfilUsuario)).ToList();

        foreach (var grupo in visibles.GroupBy(o => o.Nivel).OrderBy(g => g.Key))
        {
            var botones = grupo.Select(o => new BotonMenu(o, AbrirOpcionAsync)).ToList();

            var filas = new List<FilaBotones>();
            for (var i = 0; i < botones.Count; i += 2)
                filas.Add(new FilaBotones(botones[i], i + 1 < botones.Count ? botones[i + 1] : null));

            var expandido = _estadoPaneles.TryGetValue(grupo.Key, out var guardado)
                ? guardado
                : EstiloNivel.ExpandidoPorDefecto(grupo.Key);

            Grupos.Add(new GrupoMenu(
                grupo.Key, EstiloNivel.Titulo(grupo.Key), EstiloNivel.Descripcion(grupo.Key),
                EstiloNivel.Fondo(grupo.Key), filas, expandido,
                g => _estadoPaneles[g.Nivel] = g.Expandido));
        }

        SinOpciones = Grupos.Count == 0;

        // Traza temporal (ventana Salida de Visual Studio); quítala cuando el menú funcione.
        System.Diagnostics.Debug.WriteLine($"[Menú] Usuario '{integrante.Usuario}', perfil {integrante.PerfilUsuario}: {visibles.Count} opciones en {Grupos.Count} paneles.");
    }

    private async Task AbrirOpcionAsync(OpcionMenu opcion)
    {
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
        Grupos.Clear();
        await Shell.Current.GoToAsync("//login");
    }
}
