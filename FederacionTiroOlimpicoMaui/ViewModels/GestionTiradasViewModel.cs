using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.ViewModels;

// Una tirada editable en la pantalla del coordinador. Lleva sus propios comandos
// (en vez de buscar el ViewModel por RelativeSource, que falla con enlaces compilados).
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

    // Lo que marca el interruptor (borrador) ...
    [ObservableProperty] private bool admitido;

    // ... y lo que está guardado en la base de datos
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

public partial class GestionTiradasViewModel : ObservableObject
{
    private static readonly CultureInfo Es = new("es-ES");

    private readonly IGestionTiradasService _servicio;
    private readonly AuthState _authState;

    private List<ResumenCompeticion> _competiciones = new();
    private bool _suprimir;   // evita recargar tiradas mientras se rellena el selector

    // El selector trabaja con textos + índice (más simple y robusto que SelectedItem con objetos)
    public ObservableCollection<string> Etiquetas { get; } = new();
    public ObservableCollection<TiradaGestion> Tiradas { get; } = new();

    [ObservableProperty] private int indiceCompeticion = -1;
    [ObservableProperty] private string resumen = string.Empty;
    [ObservableProperty] private string mensaje = "Cargando...";
    [ObservableProperty] private string aviso = string.Empty;
    [ObservableProperty] private bool mostrarMensaje = true;
    [ObservableProperty] private bool ocupado;

    // ----- Árbitro de la competición seleccionada -----
    private List<Arbitro> _arbitrosActivos = new();
    private List<Arbitro?> _opcionesArbitro = new();   // paralela a EtiquetasArbitros; la posición 0 es "sin árbitro"

    public ObservableCollection<string> EtiquetasArbitros { get; } = new();

    [ObservableProperty] private int indiceArbitro = -1;
    [ObservableProperty] private bool hayCompeticion;
    [ObservableProperty] private string arbitroError = string.Empty;
    [ObservableProperty] private string arbitroOk = string.Empty;

    public GestionTiradasViewModel(IGestionTiradasService servicio, AuthState authState)
    {
        _servicio = servicio;
        _authState = authState;
    }

    partial void OnIndiceCompeticionChanged(int value)
    {
        if (_suprimir) return;
        _ = CargarTiradasAsync();
    }

    // Se llama desde OnAppearing
    public async Task CargarAsync()
    {
        Aviso = string.Empty;

        if (!_authState.EsCoordinador)
        {
            Tiradas.Clear();
            Etiquetas.Clear();
            Resumen = string.Empty;
            Mensaje = "Esta pantalla es solo para coordinadores y directores.";
            MostrarMensaje = true;
            return;
        }

        try
        {
            Ocupado = true;
            Mensaje = "Cargando...";
            MostrarMensaje = true;

            var previoId = IndiceCompeticion >= 0 && IndiceCompeticion < _competiciones.Count
                ? _competiciones[IndiceCompeticion].Competicion.Id
                : (Guid?)null;

            _competiciones = (await _servicio.ObtenerCompeticionesAsync()).ToList();
            _arbitrosActivos = (await _servicio.ObtenerArbitrosAsync()).ToList();

            var indice = previoId is null ? -1 : _competiciones.FindIndex(r => r.Competicion.Id == previoId);
            if (indice < 0) indice = _competiciones.FindIndex(r => r.Pendientes > 0); // la primera con solicitudes
            if (indice < 0 && _competiciones.Count > 0) indice = 0;

            _suprimir = true;
            Etiquetas.Clear();
            foreach (var r in _competiciones)
                Etiquetas.Add(Etiqueta(r.Competicion));
            IndiceCompeticion = -1;        // forzar el cambio para que el selector se actualice
            IndiceCompeticion = indice;
            _suprimir = false;

            await ActualizarResumenAsync();
            await CargarTiradasAsync();
        }
        catch (Exception ex)
        {
            _suprimir = false;
            System.Diagnostics.Debug.WriteLine($"[GestionTiradas] {ex}");
            Mensaje = $"No se han podido cargar las competiciones ({ex.GetType().Name}: {ex.Message})";
            MostrarMensaje = true;
        }
        finally
        {
            Ocupado = false;
        }
    }

    private static string Etiqueta(Competicion c)
        => $"{c.Modalidad?.Nombre ?? "Competición"}, {c.FechaCompeticion.ToString("d MMM yyyy", Es)}, {MisCompeticionesViewModel.Separar(c.Tipo.ToString())}";

    private async Task CargarTiradasAsync()
    {
        Tiradas.Clear();

        if (IndiceCompeticion < 0 || IndiceCompeticion >= _competiciones.Count)
        {
            HayCompeticion = false;
            Mensaje = "No hay competiciones.";
            MostrarMensaje = true;
            return;
        }

        var competicion = _competiciones[IndiceCompeticion].Competicion;
        PrepararArbitros(competicion);

        try
        {
            var lista = await _servicio.ObtenerTiradasAsync(competicion.Id);

            // Si mientras tanto se eligió otra competición, esta carga ya no vale
            if (IndiceCompeticion < 0 || IndiceCompeticion >= _competiciones.Count
                || _competiciones[IndiceCompeticion].Competicion.Id != competicion.Id)
                return;

            var maximo = competicion.Modalidad?.PuntuacionMaxima;
            Tiradas.Clear();
            foreach (var t in lista)
                Tiradas.Add(new TiradaGestion(t, maximo, GuardarAsync, RechazarAsync));

            Mensaje = "Esta competición todavía no tiene tiradas ni solicitudes.";
            MostrarMensaje = Tiradas.Count == 0;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GestionTiradas] {ex}");
            Mensaje = $"No se han podido cargar las tiradas ({ex.GetType().Name}: {ex.Message})";
            MostrarMensaje = true;
        }
    }

    private static string NombreArbitro(Arbitro a)
    {
        var nombre = $"{a.Integrante?.Nombre} {a.Integrante?.Apellidos}".Trim();
        return nombre.Length == 0 ? "Árbitro" : nombre;
    }

    // Rellena el selector de árbitro y deja marcado el que tiene la competición
    private void PrepararArbitros(Competicion competicion)
    {
        HayCompeticion = true;
        ArbitroError = ArbitroOk = string.Empty;

        var opciones = new List<Arbitro?> { null };
        opciones.AddRange(_arbitrosActivos);
        var etiquetas = new List<string> { "Sin árbitro asignado" };
        etiquetas.AddRange(_arbitrosActivos.Select(NombreArbitro));

        var indice = 0;
        var actual = competicion.Arbitro;
        if (actual is not null)
        {
            indice = opciones.FindIndex(o => o?.Id == actual.Id);
            if (indice < 0)
            {
                // El árbitro asignado se ha dado de baja: se muestra igualmente para no perderlo de vista
                opciones.Add(actual);
                etiquetas.Add($"{NombreArbitro(actual)} (de baja)");
                indice = opciones.Count - 1;
            }
        }

        _opcionesArbitro = opciones;
        EtiquetasArbitros.Clear();
        foreach (var e in etiquetas) EtiquetasArbitros.Add(e);
        IndiceArbitro = -1;      // forzar el cambio para que el selector se actualice
        IndiceArbitro = indice;
    }

    [RelayCommand]
    private async Task GuardarArbitroAsync()
    {
        if (Ocupado || IndiceCompeticion < 0 || IndiceCompeticion >= _competiciones.Count) return;

        ArbitroError = ArbitroOk = string.Empty;

        if (IndiceArbitro < 0 || IndiceArbitro >= _opcionesArbitro.Count)
        {
            ArbitroError = "Elige un árbitro, o «Sin árbitro asignado».";
            return;
        }

        var competicion = _competiciones[IndiceCompeticion].Competicion;
        var elegido = _opcionesArbitro[IndiceArbitro];

        try
        {
            Ocupado = true;
            var resultado = await _servicio.AsignarArbitroAsync(competicion.Id, elegido?.Id);

            if (resultado.Correcto)
            {
                competicion.Arbitro = elegido;   // al cambiar de competición y volver se ve el valor guardado
                ArbitroOk = resultado.Mensaje;
            }
            else
            {
                ArbitroError = resultado.Mensaje;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GestionTiradas] {ex}");
            ArbitroError = $"No se ha podido guardar el árbitro ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }

    private async Task ActualizarResumenAsync()
    {
        try
        {
            var n = await _servicio.ContarPendientesAsync();
            Resumen = n == 0 ? "Sin solicitudes pendientes"
                             : $"{n} {(n == 1 ? "solicitud pendiente" : "solicitudes pendientes")}";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GestionTiradas] {ex}");
        }
    }

    private static bool TryEntero(string? texto, out int valor)
    {
        if (string.IsNullOrWhiteSpace(texto)) { valor = 0; return true; }   // vacío = 0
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
                await ActualizarResumenAsync();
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

        var confirmado = await Shell.Current.DisplayAlert(
            "Rechazar solicitud",
            $"¿Rechazar la solicitud de {item.Deportista}? Se eliminará.",
            "Rechazar", "Cancelar");
        if (!confirmado) return;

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
                await ActualizarResumenAsync();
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
