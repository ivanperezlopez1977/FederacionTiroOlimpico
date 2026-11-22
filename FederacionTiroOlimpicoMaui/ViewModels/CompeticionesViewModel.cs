using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.ViewModels;

public partial class CompeticionFila : ObservableObject
{
    public Guid Id { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public string Detalle { get; init; } = string.Empty;
    public string Estado { get; init; } = string.Empty;
    public string Plazo { get; init; } = string.Empty;
    public string Arbitro { get; init; } = string.Empty;
    public string Participantes { get; init; } = string.Empty;
    public string Observaciones { get; init; } = string.Empty;

    // Relación del usuario con la competición: inscrito, pendiente, árbitro...
    [ObservableProperty] private string situacion = string.Empty;
    [ObservableProperty] private string mensajeError = string.Empty;
    [ObservableProperty] private bool puedeSolicitar;

    public System.Windows.Input.ICommand? Solicitar { get; init; }
}

public partial class CompeticionesViewModel : ObservableObject
{
    private const string SolicitudPendiente = "Solicitud pendiente de admisión";

    private static readonly CultureInfo Es = new("es-ES");

    private readonly IListadoCompeticionesService _listado;
    private readonly ISolicitudAltaService _solicitudes;
    private readonly ICompeticionesDeportistaService _participacion;
    private readonly AuthState _authState;

    private List<CompeticionFila> _todas = [];
    private int _carga;   // la página se reutiliza: descarta cargas que terminan tarde

    [ObservableProperty] private ObservableCollection<CompeticionFila> competiciones = [];
    [ObservableProperty] private string resumen = string.Empty;
    [ObservableProperty] private string mensaje = "Cargando...";
    [ObservableProperty] private string aviso = string.Empty;
    [ObservableProperty] private bool mostrarMensaje = true;
    [ObservableProperty] private bool mostrarFiltro;
    [ObservableProperty] private bool soloDisponibles;
    [ObservableProperty] private bool ocupado;

    public CompeticionesViewModel(
        IListadoCompeticionesService listado,
        ISolicitudAltaService solicitudes,
        ICompeticionesDeportistaService participacion,
        AuthState authState)
    {
        _listado = listado;
        _solicitudes = solicitudes;
        _participacion = participacion;
        _authState = authState;
    }

    partial void OnSoloDisponiblesChanged(bool value) => AplicarFiltro();

    // Se llama desde OnAppearing
    public async Task CargarAsync()
    {
        var carga = ++_carga;

        _todas = [];
        Competiciones = [];
        SoloDisponibles = MostrarFiltro = false;
        Resumen = Aviso = string.Empty;
        Mensaje = "Cargando...";
        MostrarMensaje = true;

        var integrante = _authState.IntegranteActual;
        if (integrante is null)
        {
            Mensaje = "No hay ninguna sesión iniciada.";
            return;
        }

        try
        {
            Ocupado = true;

            var lista = await _listado.ObtenerAsync();
            var disponibles = await _solicitudes.ObtenerDisponiblesAsync(integrante.Id);   // null = sin ficha de deportista
            var misTiradas = (await _participacion.ObtenerTiradasAsync(integrante.Id)).ToLookup(t => t.CompeticionId);

            if (carga != _carga) return;

            var idsDisponibles = disponibles?.Select(c => c.Id).ToHashSet() ?? [];

            _todas = lista
                .Select(r => CrearFila(r, integrante.Id, idsDisponibles.Contains(r.Competicion.Id), misTiradas[r.Competicion.Id]))
                .ToList();

            if (disponibles is null)
                Aviso = "Tu usuario no tiene ficha de deportista, así que no puedes solicitar el alta en competiciones.";

            MostrarFiltro = disponibles is not null && _todas.Count > 0;
            ActualizarResumen();
            AplicarFiltro();
        }
        catch (Exception ex)
        {
            if (carga != _carga) return;

            System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
            Mensaje = $"No se han podido cargar las competiciones ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            if (carga == _carga) Ocupado = false;
        }
    }

    private CompeticionFila CrearFila(CompeticionResumen r, Guid integranteId, bool disponible, IEnumerable<Tirada> misTiradas)
    {
        var c = r.Competicion;
        var arbitro = c.Arbitro?.Integrante;
        var abierta = c.Estado == Competicion.EstadoCompeticiones.Abierta;
        var tiradas = misTiradas.ToList();

        var situacion =
            tiradas.Any(t => t.Admitido) ? "Estás inscrito"
            : tiradas.Count > 0 ? SolicitudPendiente
            : c.Arbitro?.IntegranteId == integranteId ? "Eres el árbitro de esta competición"
            : abierta && DateTime.Today > c.FechaLimite.Date ? "Plazo de inscripción terminado"
            : string.Empty;

        return new CompeticionFila
        {
            Id = c.Id,
            Titulo = c.Modalidad?.Nombre ?? "Competición",
            Detalle = $"{c.FechaCompeticion.ToString("d MMM yyyy", Es)}, {MisCompeticionesViewModel.Separar(c.Tipo.ToString())}",
            Estado = c.Estado.ToString(),
            Plazo = abierta ? $"Inscripción hasta el {c.FechaLimite.ToString("d MMM yyyy", Es)}" : string.Empty,
            Arbitro = arbitro is null ? "Sin árbitro asignado" : $"Árbitro: {arbitro.Nombre} {arbitro.Apellidos}",
            Participantes = r.Participantes switch
            {
                0 => "Todavía sin deportistas admitidos",
                1 => "1 deportista admitido",
                var n => $"{n} deportistas admitidos"
            },
            Observaciones = c.Observaciones ?? string.Empty,
            Situacion = situacion,
            PuedeSolicitar = disponible,
            Solicitar = SolicitarCommand
        };
    }

    private void ActualizarResumen()
    {
        var total = _todas.Count;
        var libres = _todas.Count(f => f.PuedeSolicitar);

        Resumen = total == 0 ? string.Empty
            : $"{total} {(total == 1 ? "competición" : "competiciones")}"
              + (MostrarFiltro ? $", {libres} {(libres == 1 ? "disponible" : "disponibles")} para ti" : string.Empty);
    }

    private void AplicarFiltro()
    {
        var visibles = _todas.Where(f => !SoloDisponibles || f.PuedeSolicitar).ToList();
        Competiciones = new ObservableCollection<CompeticionFila>(visibles);

        Mensaje = _todas.Count == 0
            ? "Todavía no hay competiciones."
            : "No hay competiciones en las que puedas solicitar el alta.";
        MostrarMensaje = visibles.Count == 0;
    }

    [RelayCommand]
    private async Task SolicitarAsync(CompeticionFila? fila)
    {
        if (fila is null || Ocupado) return;

        var integrante = _authState.IntegranteActual;
        if (integrante is null) return;

        fila.MensajeError = string.Empty;

        var confirmado = await Shell.Current.DisplayAlertAsync(
            "Solicitar alta",
            $"¿Quieres solicitar el alta en {fila.Titulo} ({fila.Detalle})?",
            "Solicitar", "Cancelar");
        if (!confirmado) return;

        try
        {
            Ocupado = true;
            var resultado = await _solicitudes.SolicitarAsync(integrante.Id, fila.Id);

            if (!resultado.Correcto)
            {
                fila.MensajeError = resultado.Mensaje;
                return;
            }

            // Se actualiza solo la ficha, para no perder la posición en la lista
            fila.PuedeSolicitar = false;
            fila.Situacion = SolicitudPendiente;
            ActualizarResumen();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
            fila.MensajeError = $"No se ha podido enviar la solicitud ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }
}
