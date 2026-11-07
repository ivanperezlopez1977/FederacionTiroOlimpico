using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FederacionTiroOlimpicoMaui.Services;

namespace FederacionTiroOlimpicoMaui.ViewModels;

// Una fila del listado, con sus propios comandos (evita RelativeSource dentro del BindableLayout)
public partial class ArbitroFila : ObservableObject
{
    public Guid Id { get; }
    public string NombreCompleto { get; }
    public string Detalle { get; }
    public string Licencias { get; }
    public string Competiciones { get; }
    public bool IntegranteDeBaja { get; }

    public IRelayCommand EditarCommand { get; }
    public IRelayCommand QuitarCommand { get; }

    public ArbitroFila(ArbitroResumen r, Func<ArbitroFila, Task> editar, Func<ArbitroFila, Task> quitar)
    {
        Id = r.Id;
        NombreCompleto = $"{r.Apellidos}, {r.Nombre}";
        Detalle = $"Árbitro desde el {r.AltaArbitro:dd/MM/yyyy} · {r.Usuario}";
        Licencias = $"Nacional: {Texto(r.LicenciaNacional)}  ·  Internacional: {Texto(r.LicenciaInternacional)}";
        Competiciones = r.Competiciones switch
        {
            0 => "Sin competiciones asignadas",
            1 => "Responsable de 1 competición",
            var n => $"Responsable de {n} competiciones"
        };
        IntegranteDeBaja = r.FechaBajaIntegrante is not null;

        EditarCommand = new AsyncRelayCommand(() => editar(this));
        QuitarCommand = new AsyncRelayCommand(() => quitar(this));
    }

    private static string Texto(string? licencia) => string.IsNullOrWhiteSpace(licencia) ? "—" : licencia;
}

public partial class GestionArbitrosViewModel : ObservableObject
{
    private readonly IGestionArbitrosService _servicio;
    private readonly AuthState _authState;
    private CancellationTokenSource? _retardoBusqueda;

    // Candidatos cargados al abrir el alta y los que se ven tras filtrar (mismo orden que el selector)
    private IReadOnlyList<CandidatoArbitro> _candidatos = [];
    private List<CandidatoArbitro> _candidatosVisibles = [];

    public DateTime FechaMinima { get; } = new(1950, 1, 1);
    public DateTime FechaMaxima => DateTime.Today;

    // ---- Listado ----
    [ObservableProperty] private ObservableCollection<ArbitroFila> arbitros = [];
    [ObservableProperty] private string busqueda = string.Empty;
    [ObservableProperty] private string mensaje = string.Empty;
    [ObservableProperty] private string aviso = string.Empty;
    [ObservableProperty] private string avisoError = string.Empty;

    // ---- Formulario ----
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EnLista))]
    private bool enFormulario;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsEdicion))]
    [NotifyPropertyChangedFor(nameof(EsAlta))]
    [NotifyPropertyChangedFor(nameof(TituloFormulario))]
    [NotifyPropertyChangedFor(nameof(TextoGuardar))]
    private Guid? idEdicion;

    [ObservableProperty] private string nombreArbitro = string.Empty;      // solo al modificar
    [ObservableProperty] private string filtroCandidatos = string.Empty;
    [ObservableProperty] private IReadOnlyList<string> opcionesCandidatos = [];
    [ObservableProperty] private int indiceCandidato = -1;
    [ObservableProperty] private string avisoCandidatos = string.Empty;

    [ObservableProperty] private DateTime altaArbitro = DateTime.Today;
    [ObservableProperty] private string licenciaNacional = string.Empty;
    [ObservableProperty] private string licenciaInternacional = string.Empty;

    [ObservableProperty] private string mensajeError = string.Empty;
    [ObservableProperty] private bool ocupado;
    [ObservableProperty] private bool tienePermiso = true;

    public bool EnLista => !EnFormulario;
    public bool EsEdicion => IdEdicion is not null;
    public bool EsAlta => !EsEdicion;
    public string TituloFormulario => EsEdicion ? "Modificar árbitro" : "Nuevo árbitro";
    public string TextoGuardar => EsEdicion ? "Guardar cambios" : "Nombrar árbitro";

    public GestionArbitrosViewModel(IGestionArbitrosService servicio, AuthState authState)
    {
        _servicio = servicio;
        _authState = authState;
    }

    partial void OnBusquedaChanged(string value) => _ = BuscarConRetardoAsync();
    partial void OnFiltroCandidatosChanged(string value) => FiltrarCandidatos();

    // Se llama desde OnAppearing
    public async Task PrepararAsync()
    {
        TienePermiso = _authState.EsCoordinador;   // Coordinador o Director
        EnFormulario = false;
        Aviso = AvisoError = string.Empty;

        if (TienePermiso)
            await CargarAsync();
    }

    private async Task BuscarConRetardoAsync()
    {
        _retardoBusqueda?.Cancel();
        var cts = _retardoBusqueda = new CancellationTokenSource();
        try
        {
            await Task.Delay(300, cts.Token);
            await CargarAsync();
        }
        catch (OperationCanceledException)
        {
            // Llegó otra pulsación: esta búsqueda se descarta
        }
    }

    private async Task CargarAsync()
    {
        if (!_authState.EsCoordinador) return;

        try
        {
            Ocupado = true;
            var lista = await _servicio.BuscarAsync(Busqueda);

            Arbitros = new ObservableCollection<ArbitroFila>(
                lista.Select(r => new ArbitroFila(r, EditarAsync, QuitarAsync)));

            Mensaje = lista.Count == 0
                ? (string.IsNullOrWhiteSpace(Busqueda) ? "Todavía no hay árbitros." : "Ningún árbitro coincide con la búsqueda.")
                : string.Empty;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Árbitros] {ex}");
            Mensaje = $"No se ha podido cargar el listado ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }

    // ---------------- Formulario ----------------

    [RelayCommand]
    private async Task NuevoAsync()
    {
        if (!_authState.EsCoordinador) return;

        Aviso = AvisoError = string.Empty;
        try
        {
            _candidatos = await _servicio.ObtenerCandidatosAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Árbitros] {ex}");
            AvisoError = $"No se ha podido abrir el alta ({ex.GetType().Name}: {ex.Message})";
            return;
        }

        LimpiarFormulario();
        IdEdicion = null;
        FiltrarCandidatos();
        EnFormulario = true;
    }

    [RelayCommand]
    private void Cancelar()
    {
        MensajeError = string.Empty;
        EnFormulario = false;
    }

    private void LimpiarFormulario()
    {
        NombreArbitro = FiltroCandidatos = string.Empty;
        AltaArbitro = DateTime.Today;
        LicenciaNacional = LicenciaInternacional = string.Empty;
        MensajeError = string.Empty;
    }

    private void FiltrarCandidatos()
    {
        var terminos = FiltroCandidatos
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        _candidatosVisibles = _candidatos
            .Where(c => terminos.All(t =>
                c.Nombre.Contains(t, StringComparison.CurrentCultureIgnoreCase) ||
                c.Apellidos.Contains(t, StringComparison.CurrentCultureIgnoreCase) ||
                c.Usuario.Contains(t, StringComparison.CurrentCultureIgnoreCase)))
            .ToList();

        OpcionesCandidatos = _candidatosVisibles
            .Select(c => $"{c.Apellidos}, {c.Nombre} ({c.Usuario})")
            .ToList();
        IndiceCandidato = _candidatosVisibles.Count > 0 ? 0 : -1;

        AvisoCandidatos = _candidatos.Count == 0
            ? "No hay integrantes disponibles: todos los integrantes activos ya son árbitros."
            : _candidatosVisibles.Count == 0 ? "Ningún integrante coincide con el filtro." : string.Empty;
    }

    private async Task EditarAsync(ArbitroFila fila)
    {
        if (!_authState.EsCoordinador) return;

        Aviso = AvisoError = string.Empty;
        try
        {
            var datos = await _servicio.ObtenerAsync(fila.Id);
            if (datos is null)
            {
                AvisoError = "El árbitro ya no existe.";
                await CargarAsync();
                return;
            }

            LimpiarFormulario();
            NombreArbitro = fila.NombreCompleto;
            AltaArbitro = datos.AltaArbitro < FechaMinima ? FechaMinima
                        : datos.AltaArbitro > FechaMaxima ? FechaMaxima
                        : datos.AltaArbitro;
            LicenciaNacional = datos.LicenciaNacional ?? string.Empty;
            LicenciaInternacional = datos.LicenciaInternacional ?? string.Empty;

            IdEdicion = fila.Id;
            EnFormulario = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Árbitros] {ex}");
            AvisoError = $"No se ha podido abrir el árbitro ({ex.GetType().Name}: {ex.Message})";
        }
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (Ocupado) return;

        MensajeError = string.Empty;

        // Los botones del menú ya están limitados; esta es la segunda barrera
        if (!_authState.EsCoordinador)
        {
            MensajeError = "Solo los perfiles Coordinador y Director pueden gestionar árbitros.";
            return;
        }

        if (AltaArbitro.Date > DateTime.Today)
        {
            MensajeError = "La fecha de alta como árbitro no puede ser futura.";
            return;
        }

        var datos = new DatosArbitro(AltaArbitro.Date, Vacio(LicenciaNacional), Vacio(LicenciaInternacional));

        try
        {
            Ocupado = true;

            ResultadoArbitro resultado;
            if (IdEdicion is { } id)
            {
                resultado = await _servicio.ActualizarAsync(id, datos);
            }
            else
            {
                if (IndiceCandidato < 0 || IndiceCandidato >= _candidatosVisibles.Count)
                {
                    MensajeError = "Elige el integrante que será árbitro.";
                    return;
                }
                resultado = await _servicio.CrearAsync(_candidatosVisibles[IndiceCandidato].IntegranteId, datos);
            }

            if (!resultado.Correcto)
            {
                MensajeError = resultado.Mensaje;
                return;
            }

            EnFormulario = false;
            LimpiarFormulario();
            Aviso = resultado.Mensaje;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Árbitros] {ex}");
            MensajeError = $"No se ha podido guardar ({ex.GetType().Name}: {ex.Message})";
            return;
        }
        finally
        {
            Ocupado = false;
        }

        await CargarAsync();
    }

    // ---------------- Quitar la condición de árbitro ----------------

    private async Task QuitarAsync(ArbitroFila fila)
    {
        if (!_authState.EsCoordinador || Ocupado) return;

        var confirmado = await Shell.Current.DisplayAlert(
            "Quitar árbitro",
            $"{fila.NombreCompleto}\n\nDejará de ser árbitro, pero seguirá siendo integrante de la federación. " +
            "No se puede hacer si es el árbitro responsable de alguna competición.\n\n¿Continuar?",
            "Quitar", "Cancelar");

        if (!confirmado) return;

        Aviso = AvisoError = string.Empty;
        try
        {
            Ocupado = true;
            var resultado = await _servicio.EliminarAsync(fila.Id);

            if (resultado.Correcto) Aviso = resultado.Mensaje;
            else AvisoError = resultado.Mensaje;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Árbitros] {ex}");
            AvisoError = $"No se ha podido completar la operación ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }

        await CargarAsync();
    }

    private static string? Vacio(string texto)
        => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
