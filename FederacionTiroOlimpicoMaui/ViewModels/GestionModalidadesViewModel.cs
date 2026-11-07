using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FederacionTiroOlimpicoMaui.Services;

namespace FederacionTiroOlimpicoMaui.ViewModels;

// Una fila del listado, con sus propios comandos (evita RelativeSource dentro del BindableLayout)
public partial class ModalidadFila : ObservableObject
{
    public Guid Id { get; }
    public string Nombre { get; }
    public string Detalle { get; }
    public string Competiciones { get; }
    public bool Olimpica { get; }

    public IRelayCommand EditarCommand { get; }
    public IRelayCommand EliminarCommand { get; }

    public ModalidadFila(ModalidadResumen r, Func<ModalidadFila, Task> editar, Func<ModalidadFila, Task> eliminar)
    {
        Id = r.Id;
        Nombre = r.Nombre;
        Olimpica = r.Olimpica;

        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(r.TipoArma)) partes.Add(r.TipoArma!);
        if (r.NumeroSeries is { } s) partes.Add(s == 1 ? "1 serie" : $"{s} series");
        if (r.DisparosSerie is { } d) partes.Add($"{d} disparos/serie");
        if (r.PuntuacionMaxima is { } p) partes.Add($"máx. {p} puntos");
        Detalle = partes.Count > 0 ? string.Join(" · ", partes) : "Sin datos técnicos";

        Competiciones = r.Competiciones switch
        {
            0 => "Sin competiciones",
            1 => "Usada en 1 competición",
            var n => $"Usada en {n} competiciones"
        };

        EditarCommand = new AsyncRelayCommand(() => editar(this));
        EliminarCommand = new AsyncRelayCommand(() => eliminar(this));
    }
}

public partial class GestionModalidadesViewModel : ObservableObject
{
    private readonly IGestionModalidadesService _servicio;
    private readonly AuthState _authState;
    private CancellationTokenSource? _retardoBusqueda;

    // ---- Listado ----
    [ObservableProperty] private ObservableCollection<ModalidadFila> modalidades = [];
    [ObservableProperty] private string busqueda = string.Empty;
    [ObservableProperty] private string mensaje = string.Empty;
    [ObservableProperty] private string aviso = string.Empty;
    [ObservableProperty] private string avisoError = string.Empty;

    // ---- Formulario ----
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EnLista))]
    private bool enFormulario;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TituloFormulario))]
    [NotifyPropertyChangedFor(nameof(TextoGuardar))]
    private Guid? idEdicion;

    [ObservableProperty] private string nombre = string.Empty;
    [ObservableProperty] private string descripcion = string.Empty;
    [ObservableProperty] private string observaciones = string.Empty;
    [ObservableProperty] private string tipoArma = string.Empty;
    [ObservableProperty] private string numeroSeries = string.Empty;
    [ObservableProperty] private string disparosSerie = string.Empty;
    [ObservableProperty] private string puntuacionMaxima = string.Empty;
    [ObservableProperty] private bool olimpica;

    [ObservableProperty] private string mensajeError = string.Empty;
    [ObservableProperty] private bool ocupado;
    [ObservableProperty] private bool tienePermiso = true;

    public bool EnLista => !EnFormulario;
    public string TituloFormulario => IdEdicion is null ? "Nueva modalidad" : "Modificar modalidad";
    public string TextoGuardar => IdEdicion is null ? "Crear modalidad" : "Guardar cambios";

    public GestionModalidadesViewModel(IGestionModalidadesService servicio, AuthState authState)
    {
        _servicio = servicio;
        _authState = authState;
    }

    partial void OnBusquedaChanged(string value) => _ = BuscarConRetardoAsync();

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

            Modalidades = new ObservableCollection<ModalidadFila>(
                lista.Select(r => new ModalidadFila(r, EditarAsync, EliminarAsync)));

            Mensaje = lista.Count == 0
                ? (string.IsNullOrWhiteSpace(Busqueda) ? "Todavía no hay modalidades." : "Ninguna modalidad coincide con la búsqueda.")
                : string.Empty;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Modalidades] {ex}");
            Mensaje = $"No se ha podido cargar el listado ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }

    // ---------------- Formulario ----------------

    [RelayCommand]
    private void Nueva()
    {
        if (!_authState.EsCoordinador) return;

        Aviso = AvisoError = string.Empty;
        LimpiarFormulario();
        IdEdicion = null;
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
        Nombre = Descripcion = Observaciones = TipoArma = string.Empty;
        NumeroSeries = DisparosSerie = PuntuacionMaxima = string.Empty;
        Olimpica = false;
        MensajeError = string.Empty;
    }

    private async Task EditarAsync(ModalidadFila fila)
    {
        if (!_authState.EsCoordinador) return;

        Aviso = AvisoError = string.Empty;
        try
        {
            var d = await _servicio.ObtenerAsync(fila.Id);
            if (d is null)
            {
                AvisoError = "La modalidad ya no existe.";
                await CargarAsync();
                return;
            }

            LimpiarFormulario();
            Nombre = d.Nombre;
            Descripcion = d.Descripcion ?? string.Empty;
            Observaciones = d.Observaciones ?? string.Empty;
            TipoArma = d.TipoArma ?? string.Empty;
            NumeroSeries = d.NumeroSeries?.ToString() ?? string.Empty;
            DisparosSerie = d.DisparosSerie?.ToString() ?? string.Empty;
            PuntuacionMaxima = d.PuntuacionMaxima?.ToString() ?? string.Empty;
            Olimpica = d.Olimpica;

            IdEdicion = fila.Id;
            EnFormulario = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Modalidades] {ex}");
            AvisoError = $"No se ha podido abrir la modalidad ({ex.GetType().Name}: {ex.Message})";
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
            MensajeError = "Solo los perfiles Coordinador y Director pueden gestionar modalidades.";
            return;
        }

        var nombre = Nombre.Trim();
        if (nombre.Length == 0)
        {
            MensajeError = "El nombre de la modalidad es obligatorio.";
            return;
        }

        if (!TryEntero(NumeroSeries, "El número de series", out var series, out var error) ||
            !TryEntero(DisparosSerie, "Los disparos por serie", out var disparos, out error) ||
            !TryEntero(PuntuacionMaxima, "La puntuación máxima", out var maxima, out error))
        {
            MensajeError = error;
            return;
        }

        var datos = new DatosModalidad(
            nombre, Vacio(Descripcion), Vacio(Observaciones), Vacio(TipoArma),
            series, disparos, maxima, Olimpica);

        try
        {
            Ocupado = true;

            var resultado = IdEdicion is { } id
                ? await _servicio.ActualizarAsync(id, datos)
                : await _servicio.CrearAsync(datos);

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
            System.Diagnostics.Debug.WriteLine($"[Modalidades] {ex}");
            MensajeError = $"No se ha podido guardar ({ex.GetType().Name}: {ex.Message})";
            return;
        }
        finally
        {
            Ocupado = false;
        }

        await CargarAsync();
    }

    // ---------------- Eliminar ----------------

    private async Task EliminarAsync(ModalidadFila fila)
    {
        if (!_authState.EsCoordinador || Ocupado) return;

        var confirmado = await Shell.Current.DisplayAlert(
            "Eliminar modalidad",
            $"{fila.Nombre}\n\nSe eliminará definitivamente. No se puede hacer si hay competiciones que la usan.\n\n¿Continuar?",
            "Eliminar", "Cancelar");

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
            System.Diagnostics.Debug.WriteLine($"[Modalidades] {ex}");
            AvisoError = $"No se ha podido completar la operación ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }

        await CargarAsync();
    }

    // Vacío = sin valor; si hay texto debe ser un entero positivo
    private static bool TryEntero(string texto, string campo, out int? valor, out string error)
    {
        valor = null;
        error = string.Empty;

        var t = texto.Trim();
        if (t.Length == 0) return true;

        if (!int.TryParse(t, out var n) || n <= 0)
        {
            error = $"{campo} debe ser un número entero mayor que 0 (o déjalo en blanco).";
            return false;
        }

        valor = n;
        return true;
    }

    private static string? Vacio(string texto)
        => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
