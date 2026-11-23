using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoModelo;
using System.Collections.ObjectModel;
using System.Globalization;

namespace FederacionTiroOlimpicoMaui.ViewModels;

public partial class TiradaGestion : ObservableObject
{
    private readonly Func<TiradaGestion, Task> _guardar;
    private readonly Func<TiradaGestion, Task> _rechazar;

    public Guid Id { get; }
    public string Deportista { get; }
    public string Categoria { get; }
    public string EtiquetaPuntuacion { get; }

    [ObservableProperty] private string tandaTexto;
    [ObservableProperty] private string puestoTexto;
    [ObservableProperty] private string puntuacionTexto;

    [ObservableProperty] private bool admitido;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Estado))]
    private bool pendiente;

    [ObservableProperty] private string mensajeError = string.Empty;
    [ObservableProperty] private string mensajeOk = string.Empty;

    public string Estado => Pendiente ? "Solicitud pendiente" : "Admitido";

    public TiradaGestion(Tirada t, int? maximo, Func<TiradaGestion, Task> guardar, Func<TiradaGestion, Task> rechazar)
    {
        _guardar = guardar;
        _rechazar = rechazar;

        Id = t.Id;
        var i = t.Deportista?.Integrante;
        Deportista = i is null ? "Deportista" : $"{i.Nombre} {i.Apellidos}";
        Categoria = t.Deportista?.Categoria.ToString() ?? string.Empty;
        EtiquetaPuntuacion = maximo is null ? "Puntuación" : $"Puntuación (máx. {maximo})";

        tandaTexto = t.Tanda.ToString();
        puestoTexto = t.Puesto.ToString();
        puntuacionTexto = t.Puntuacion.ToString();
        admitido = t.Admitido;
        pendiente = !t.Admitido;
    }

    [RelayCommand]
    private Task GuardarAsync() => _guardar(this);

    [RelayCommand]
    private Task RechazarAsync() => _rechazar(this);
}

// Tiradas de una competición: solicitudes, tandas, puestos y puntuaciones.
// Se abre desde «Gestionar competiciones» con ?id=<competición>.
public partial class GestionTiradasViewModel : ObservableObject, IQueryAttributable
{
    private static readonly CultureInfo Es = new("es-ES");

    private readonly IGestionTiradasService _servicio;
    private readonly AuthState _authState;

    private Guid? _competicionId;
    private Competicion? _competicion;

    public ObservableCollection<TiradaGestion> Tiradas { get; } = new();

    [ObservableProperty] private string titulo = "Competición";
    [ObservableProperty] private string resumen = string.Empty;
    [ObservableProperty] private string mensaje = "Cargando...";
    [ObservableProperty] private string aviso = string.Empty;
    [ObservableProperty] private string avisoError = string.Empty;
    [ObservableProperty] private bool mostrarMensaje = true;
    [ObservableProperty] private bool ocupado;
    [ObservableProperty] private bool puedeDistribuir;

    public GestionTiradasViewModel(IGestionTiradasService servicio, AuthState authState)
    {
        _servicio = servicio;
        _authState = authState;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var valor) && Guid.TryParse(valor?.ToString(), out var id))
            _competicionId = id;
    }

    // Se llama desde OnAppearing
    public async Task CargarAsync()
    {
        Aviso = AvisoError = string.Empty;

        if (!_authState.EsCoordinador)
        {
            Tiradas.Clear();
            PuedeDistribuir = false;
            Mensaje = "Esta pantalla es solo para coordinadores y directores.";
            MostrarMensaje = true;
            return;
        }

        if (_competicionId is null)
        {
            Tiradas.Clear();
            PuedeDistribuir = false;
            Mensaje = "Elige la competición desde «Gestionar competiciones».";
            MostrarMensaje = true;
            return;
        }

        try
        {
            Ocupado = true;
            Mensaje = "Cargando...";
            MostrarMensaje = true;
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GestionTiradas] {ex}");
            Mensaje = $"No se ha podido cargar la competición ({ex.GetType().Name}: {ex.Message})";
            MostrarMensaje = true;
        }
        finally
        {
            Ocupado = false;
        }
    }

    private async Task RecargarAsync()
    {
        Tiradas.Clear();

        var competiciones = await _servicio.ObtenerCompeticionesAsync();
        var resumenCompeticion = competiciones.FirstOrDefault(r => r.Competicion.Id == _competicionId);

        if (resumenCompeticion is null)
        {
            _competicion = null;
            PuedeDistribuir = false;
            Titulo = "Competición";
            Resumen = string.Empty;
            Mensaje = "La competición ya no existe.";
            MostrarMensaje = true;
            return;
        }

        _competicion = resumenCompeticion.Competicion;
        Titulo = Etiqueta(_competicion);

        var lista = await _servicio.ObtenerTiradasAsync(_competicion.Id);

        var maximo = _competicion.Modalidad?.PuntuacionMaxima;
        foreach (var t in lista)
            Tiradas.Add(new TiradaGestion(t, maximo, GuardarAsync, RechazarAsync));

        ActualizarResumen();
        PuedeDistribuir = _competicion.Estado != Competicion.EstadoCompeticiones.Finalizada && Tiradas.Count > 0;

        Mensaje = "Esta competición todavía no tiene tiradas ni solicitudes.";
        MostrarMensaje = Tiradas.Count == 0;
    }

    private static string Etiqueta(Competicion c)
        => $"{c.Modalidad?.Nombre ?? "Competición"}, {c.FechaCompeticion.ToString("d MMM yyyy", Es)}, {MisCompeticionesViewModel.Separar(c.Tipo.ToString())}";

    private void ActualizarResumen()
    {
        var admitidos = Tiradas.Count(t => !t.Pendiente);
        var pendientes = Tiradas.Count(t => t.Pendiente);
        Resumen = pendientes == 0
            ? $"{admitidos} admitido(s)"
            : $"{admitidos} admitido(s) · {pendientes} solicitud(es) pendiente(s)";
    }

    // ---------------- Distribución automática ----------------

    [RelayCommand]
    private async Task DistribuirAsync()
    {
        if (Ocupado || _competicion is null || !_authState.EsCoordinador) return;

        Aviso = AvisoError = string.Empty;

        var admitidos = Tiradas.Count(t => !t.Pendiente);
        var pendientes = Tiradas.Count(t => t.Pendiente);

        var incluirPendientes = false;
        if (pendientes > 0)
        {
            const string soloAdmitidos = "Solo los admitidos";
            var tambienPendientes = $"Admitir también las {pendientes} solicitud(es) pendiente(s)";

            var opciones = admitidos > 0
                ? new[] { tambienPendientes, soloAdmitidos }
                : new[] { tambienPendientes };

            var elegido = await Shell.Current.DisplayActionSheetAsync(
                "¿A quién se distribuye?", "Cancelar", null, opciones);

            if (elegido == tambienPendientes) incluirPendientes = true;
            else if (elegido != soloAdmitidos) return;   // canceló
        }

        var total = admitidos + (incluirPendientes ? pendientes : 0);

        var texto = await Shell.Current.DisplayPromptAsync(
            "Distribuir tandas y puestos",
            $"Se sortearán {total} deportista(s) en el menor número de tandas posible. " +
            "Las tandas y puestos que ya hubiera se sustituyen.\n\n¿Cuántos puestos hay por tanda? (1 a 40)",
            "Distribuir", "Cancelar", "40", 2, Keyboard.Numeric, "40");

        if (texto is null) return;   // canceló

        if (!int.TryParse(texto.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var puestos))
        {
            AvisoError = "Los puestos por tanda deben ser un número.";
            return;
        }

        try
        {
            Ocupado = true;
            var resultado = await _servicio.DistribuirAsync(_competicion.Id, puestos, incluirPendientes);

            if (!resultado.Correcto)
            {
                AvisoError = resultado.Mensaje;
                return;
            }

            await RecargarAsync();
            Aviso = resultado.Mensaje;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GestionTiradas] {ex}");
            AvisoError = $"No se ha podido distribuir ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }

    private static bool TryEntero(string? texto, out int valor)
    {
        if (string.IsNullOrWhiteSpace(texto)) { valor = 0; return true; }
        return int.TryParse(texto.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out valor);
    }

    private async Task GuardarAsync(TiradaGestion item)
    {
        if (Ocupado) return;

        item.MensajeError = item.MensajeOk = string.Empty;
        Aviso = string.Empty;

        if (!TryEntero(item.TandaTexto, out var tanda)
            || !TryEntero(item.PuestoTexto, out var puesto)
            || !TryEntero(item.PuntuacionTexto, out var puntuacion))
        {
            item.MensajeError = "Tanda, puesto y puntuación deben ser números enteros.";
            return;
        }

        try
        {
            Ocupado = true;
            var resultado = await _servicio.GuardarAsync(item.Id, item.Admitido, tanda, puesto, puntuacion);

            if (resultado.Correcto)
            {
                item.TandaTexto = tanda.ToString();
                item.PuestoTexto = puesto.ToString();
                item.PuntuacionTexto = puntuacion.ToString();
                item.Pendiente = !item.Admitido;
                item.MensajeOk = resultado.Mensaje;
                ActualizarResumen();
            }
            else
            {
                item.MensajeError = resultado.Mensaje;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GestionTiradas] {ex}");
            item.MensajeError = $"No se ha podido guardar ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }

    private async Task RechazarAsync(TiradaGestion item)
    {
        if (Ocupado) return;

        item.MensajeError = item.MensajeOk = string.Empty;
        Aviso = string.Empty;

        var confirmado = await Shell.Current.DisplayAlertAsync(
            "Rechazar solicitud",
            $"¿Rechazar la solicitud de {item.Deportista}? Se eliminará.",
            "Rechazar", "Cancelar");

        if (!confirmado)
            return;

        try
        {
            Ocupado = true;
            var resultado = await _servicio.RechazarAsync(item.Id);

            if (resultado.Correcto)
            {
                Tiradas.Remove(item);
                Aviso = $"Solicitud de {item.Deportista} rechazada.";
                if (Tiradas.Count == 0)
                {
                    Mensaje = "Esta competición todavía no tiene tiradas ni solicitudes.";
                    MostrarMensaje = true;
                }
                ActualizarResumen();
            }
            else
            {
                item.MensajeError = resultado.Mensaje;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GestionTiradas] {ex}");
            item.MensajeError = $"No se ha podido rechazar ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }
}
