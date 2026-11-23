using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.ViewModels;

public partial class CompeticionAdminFila : ObservableObject
{
    public Guid Id { get; }
    public Competicion.EstadoCompeticiones Estado { get; }
    public string Titulo { get; }
    public string Detalle { get; }
    public string Plazo { get; }
    public string Participacion { get; }
    public string Observaciones { get; }
    public string EstadoTexto { get; }
    public Color ColorEstado { get; }

    public bool PuedeEditar { get; }
    public bool PuedeCambiarEstado { get; }
    public bool PuedeInscribir { get; }

    public IRelayCommand EditarCommand { get; }
    public IRelayCommand CambiarEstadoCommand { get; }
    public IRelayCommand InscribirCommand { get; }
    public IRelayCommand EliminarCommand { get; }
    public IRelayCommand TiradasCommand { get; }

    public CompeticionAdminFila(
        CompeticionGestionResumen r,
        Func<CompeticionAdminFila, Task> editar, Func<CompeticionAdminFila, Task> cambiarEstado,
        Func<CompeticionAdminFila, Task> inscribir, Func<CompeticionAdminFila, Task> eliminar,
        Func<CompeticionAdminFila, Task> tiradas)
    {
        Id = r.Id;
        Estado = r.Estado;
        Titulo = $"{r.Fecha:dd/MM/yyyy} · {r.Modalidad}";
        Detalle = $"{GestionCompeticionesViewModel.TextoTipo(r.Tipo)} · " +
                  (r.Arbitro is null ? "Sin árbitro asignado" : $"Árbitro: {r.Arbitro}");
        Plazo = $"Inscripción hasta el {r.FechaLimite:dd/MM/yyyy}";
        Participacion = r.Pendientes > 0
            ? $"{r.Inscritos} inscritos · {r.Pendientes} solicitud(es) pendiente(s)"
            : $"{r.Inscritos} inscritos";
        Observaciones = r.Observaciones ?? string.Empty;

        (EstadoTexto, ColorEstado) = r.Estado switch
        {
            Competicion.EstadoCompeticiones.Abierta => ("Abierta", Color.FromArgb("#1B6E3A")),
            Competicion.EstadoCompeticiones.Cerrada => ("Cerrada", Color.FromArgb("#5B6670")),
            _ => ("Finalizada", Color.FromArgb("#3B4A57"))
        };

        PuedeEditar = r.Estado != Competicion.EstadoCompeticiones.Finalizada;
        PuedeCambiarEstado = r.Estado != Competicion.EstadoCompeticiones.Finalizada;
        PuedeInscribir = r.Estado == Competicion.EstadoCompeticiones.Abierta;

        EditarCommand = new AsyncRelayCommand(() => editar(this));
        CambiarEstadoCommand = new AsyncRelayCommand(() => cambiarEstado(this));
        InscribirCommand = new AsyncRelayCommand(() => inscribir(this));
        EliminarCommand = new AsyncRelayCommand(() => eliminar(this));
        TiradasCommand = new AsyncRelayCommand(() => tiradas(this));
    }
}

public enum ModoCompeticiones { Lista, Competicion, Inscripcion }

public partial class GestionCompeticionesViewModel : ObservableObject
{
    // El orden de estas listas es el de los selectores de la pantalla
    private static readonly Competicion.TipoCompeticiones[] TiposDisponibles =
    [
        Competicion.TipoCompeticiones.Preparatoria, Competicion.TipoCompeticiones.FinalRegional,
        Competicion.TipoCompeticiones.FinalNacional, Competicion.TipoCompeticiones.Complementaria,
        Competicion.TipoCompeticiones.Open, Competicion.TipoCompeticiones.InterClubs
    ];

    public static string TextoTipo(Competicion.TipoCompeticiones tipo) => tipo switch
    {
        Competicion.TipoCompeticiones.Preparatoria => "Preparatoria",
        Competicion.TipoCompeticiones.FinalRegional => "Final regional",
        Competicion.TipoCompeticiones.FinalNacional => "Final nacional",
        Competicion.TipoCompeticiones.Complementaria => "Complementaria",
        Competicion.TipoCompeticiones.Open => "Open",
        _ => "Inter clubs"
    };

    private static readonly Competicion.EstadoCompeticiones?[] FiltrosEstadoValores =
    [
        null, Competicion.EstadoCompeticiones.Abierta,
        Competicion.EstadoCompeticiones.Cerrada, Competicion.EstadoCompeticiones.Finalizada
    ];

    private readonly IGestionCompeticionesService _servicio;
    private readonly AuthState _authState;

    private IReadOnlyList<CompeticionGestionResumen> _todas = [];
    private OpcionesCompeticion _opciones = new([], []);
    private IReadOnlyList<CandidatoInscripcion> _candidatos = [];
    private List<CandidatoInscripcion> _candidatosVisibles = [];
    private Guid _competicionInscripcion;

    public IReadOnlyList<string> Tipos { get; } = TiposDisponibles.Select(TextoTipo).ToList();
    public IReadOnlyList<string> FiltrosEstado { get; } = ["Todas", "Abiertas", "Cerradas", "Finalizadas"];

    // ---- Listado ----
    [ObservableProperty] private ObservableCollection<CompeticionAdminFila> competiciones = [];
    [ObservableProperty] private string busqueda = string.Empty;
    [ObservableProperty] private int indiceFiltroEstado;
    [ObservableProperty] private string mensaje = string.Empty;
    [ObservableProperty] private string aviso = string.Empty;
    [ObservableProperty] private string avisoError = string.Empty;

    // ---- Modo de la pantalla ----
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EnLista))]
    [NotifyPropertyChangedFor(nameof(EnFormulario))]
    [NotifyPropertyChangedFor(nameof(EnInscripcion))]
    private ModoCompeticiones modo = ModoCompeticiones.Lista;

    public bool EnLista => Modo == ModoCompeticiones.Lista;
    public bool EnFormulario => Modo == ModoCompeticiones.Competicion;
    public bool EnInscripcion => Modo == ModoCompeticiones.Inscripcion;

    // ---- Formulario de competición ----
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TituloFormulario))]
    [NotifyPropertyChangedFor(nameof(TextoGuardar))]
    private Guid? idEdicion;

    [ObservableProperty] private DateTime fechaMinima = DateTime.Today;
    [ObservableProperty] private DateTime fecha = DateTime.Today.AddDays(30);
    [ObservableProperty] private int indiceTipo;
    [ObservableProperty] private IReadOnlyList<string> nombresModalidades = [];
    [ObservableProperty] private int indiceModalidad = -1;
    [ObservableProperty] private IReadOnlyList<string> nombresArbitros = [];
    [ObservableProperty] private int indiceArbitro;              // 0 = sin árbitro
    [ObservableProperty] private string observaciones = string.Empty;

    public DateTime FechaMaxima => DateTime.Today.AddYears(10);
    public string TituloFormulario => IdEdicion is null ? "Nueva competición" : "Modificar competición";
    public string TextoGuardar => IdEdicion is null ? "Crear competición" : "Guardar cambios";

    // ---- Formulario de inscripción ----
    [ObservableProperty] private string tituloInscripcion = string.Empty;
    [ObservableProperty] private string filtroCandidatos = string.Empty;
    [ObservableProperty] private IReadOnlyList<string> opcionesCandidatos = [];
    [ObservableProperty] private int indiceCandidato = -1;
    [ObservableProperty] private string avisoCandidatos = string.Empty;
    [ObservableProperty] private string tandaTexto = "1";
    [ObservableProperty] private string puestoTexto = string.Empty;

    [ObservableProperty] private string mensajeError = string.Empty;
    [ObservableProperty] private bool ocupado;
    [ObservableProperty] private bool tienePermiso = true;

    public GestionCompeticionesViewModel(IGestionCompeticionesService servicio, AuthState authState)
    {
        _servicio = servicio;
        _authState = authState;
    }

    partial void OnBusquedaChanged(string value) => AplicarFiltro();
    partial void OnIndiceFiltroEstadoChanged(int value) => AplicarFiltro();
    partial void OnFiltroCandidatosChanged(string value) => FiltrarCandidatos();

    // Se llama desde OnAppearing
    public async Task PrepararAsync()
    {
        TienePermiso = _authState.EsCoordinador;   // Coordinador o Director
        Modo = ModoCompeticiones.Lista;
        Aviso = AvisoError = string.Empty;

        if (TienePermiso)
            await CargarAsync();
    }

    private async Task CargarAsync()
    {
        if (!_authState.EsCoordinador) return;

        try
        {
            Ocupado = true;
            _todas = await _servicio.ListarAsync();
            AplicarFiltro();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
            Mensaje = $"No se ha podido cargar el listado ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }

    // El filtro se aplica en memoria sobre la lista ya cargada
    private void AplicarFiltro()
    {
        var terminos = Busqueda.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var estado = IndiceFiltroEstado >= 0 && IndiceFiltroEstado < FiltrosEstadoValores.Length
            ? FiltrosEstadoValores[IndiceFiltroEstado]
            : null;

        var filas = _todas
            .Where(r => estado is null || r.Estado == estado)
            .Where(r =>
            {
                var texto = $"{r.Modalidad} {TextoTipo(r.Tipo)} {r.Arbitro} {r.Observaciones} {r.Fecha:dd/MM/yyyy}";
                return terminos.All(t => texto.Contains(t, StringComparison.CurrentCultureIgnoreCase));
            })
            .Select(r => new CompeticionAdminFila(r, EditarAsync, CambiarEstadoAsync, InscribirAsync, EliminarAsync, AbrirTiradasAsync))
            .ToList();

        Competiciones = new ObservableCollection<CompeticionAdminFila>(filas);

        Mensaje = filas.Count == 0
            ? (_todas.Count == 0 ? "Todavía no hay competiciones." : "Ninguna competición coincide con el filtro.")
            : string.Empty;
    }

    // ---------------- Alta y modificación ----------------

    [RelayCommand]
    private async Task NuevaAsync()
    {
        if (!_authState.EsCoordinador) return;

        Aviso = AvisoError = string.Empty;
        if (!await CargarOpcionesAsync()) return;

        IdEdicion = null;
        FechaMinima = DateTime.Today;
        Fecha = DateTime.Today.AddDays(30);
        IndiceTipo = 0;
        IndiceModalidad = _opciones.Modalidades.Count > 0 ? 0 : -1;
        IndiceArbitro = 0;
        Observaciones = string.Empty;
        MensajeError = string.Empty;
        Modo = ModoCompeticiones.Competicion;
    }

    private async Task EditarAsync(CompeticionAdminFila fila)
    {
        if (!_authState.EsCoordinador) return;

        Aviso = AvisoError = string.Empty;
        try
        {
            var datos = await _servicio.ObtenerAsync(fila.Id);
            if (datos is null)
            {
                AvisoError = "La competición ya no existe.";
                await CargarAsync();
                return;
            }

            if (!await CargarOpcionesAsync()) return;

            IdEdicion = fila.Id;
            FechaMinima = new DateTime(2000, 1, 1);   // al editar se permite conservar una fecha pasada
            Fecha = datos.Fecha;
            IndiceTipo = Math.Max(0, Array.IndexOf(TiposDisponibles, datos.Tipo));
            IndiceModalidad = _opciones.Modalidades.ToList().FindIndex(m => m.Id == datos.ModalidadId);
            IndiceArbitro = datos.ArbitroId is { } a
                ? Math.Max(0, _opciones.Arbitros.ToList().FindIndex(x => x.Id == a) + 1)
                : 0;
            Observaciones = datos.Observaciones ?? string.Empty;
            MensajeError = string.Empty;
            Modo = ModoCompeticiones.Competicion;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
            AvisoError = $"No se ha podido abrir la competición ({ex.GetType().Name}: {ex.Message})";
        }
    }

    // Carga modalidades y árbitros para los selectores; false si no se puede continuar
    private async Task<bool> CargarOpcionesAsync()
    {
        try
        {
            _opciones = await _servicio.ObtenerOpcionesAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
            AvisoError = $"No se han podido cargar los datos del formulario ({ex.GetType().Name}: {ex.Message})";
            return false;
        }

        if (_opciones.Modalidades.Count == 0)
        {
            AvisoError = "Antes de crear una competición hay que crear al menos una modalidad.";
            return false;
        }

        NombresModalidades = _opciones.Modalidades.Select(m => m.Nombre).ToList();
        NombresArbitros = new[] { "Sin árbitro" }.Concat(_opciones.Arbitros.Select(a => a.Nombre)).ToList();
        return true;
    }

    [RelayCommand]
    private void Cancelar()
    {
        MensajeError = string.Empty;
        Modo = ModoCompeticiones.Lista;
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (Ocupado) return;

        MensajeError = string.Empty;

        if (!_authState.EsCoordinador)
        {
            MensajeError = "Solo los perfiles Coordinador y Director pueden gestionar competiciones.";
            return;
        }

        if (IndiceModalidad < 0 || IndiceModalidad >= _opciones.Modalidades.Count)
        {
            MensajeError = "Elige la modalidad.";
            return;
        }

        if (IndiceTipo < 0 || IndiceTipo >= TiposDisponibles.Length)
        {
            MensajeError = "Elige el tipo de competición.";
            return;
        }

        Guid? arbitroId = IndiceArbitro > 0 && IndiceArbitro <= _opciones.Arbitros.Count
            ? _opciones.Arbitros[IndiceArbitro - 1].Id
            : null;

        var observaciones = string.IsNullOrWhiteSpace(Observaciones) ? null : Observaciones.Trim();

        var datos = new DatosCompeticion(
            Fecha.Date, TiposDisponibles[IndiceTipo], _opciones.Modalidades[IndiceModalidad].Id,
            arbitroId, observaciones);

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

            Modo = ModoCompeticiones.Lista;
            Aviso = resultado.Mensaje;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
            MensajeError = $"No se ha podido guardar ({ex.GetType().Name}: {ex.Message})";
            return;
        }
        finally
        {
            Ocupado = false;
        }

        await CargarAsync();
    }

    // ---------------- Cambiar estado ----------------

    private async Task CambiarEstadoAsync(CompeticionAdminFila fila)
    {
        if (!_authState.EsCoordinador || Ocupado) return;

        // Solo se ofrecen los cambios permitidos desde el estado actual
        var opciones = fila.Estado switch
        {
            Competicion.EstadoCompeticiones.Abierta =>
                new[] { ("Cerrar inscripciones", Competicion.EstadoCompeticiones.Cerrada) },
            Competicion.EstadoCompeticiones.Cerrada =>
                new[] { ("Reabrir inscripciones", Competicion.EstadoCompeticiones.Abierta),
                        ("Finalizar competición", Competicion.EstadoCompeticiones.Finalizada) },
            _ => Array.Empty<(string, Competicion.EstadoCompeticiones)>()
        };

        if (opciones.Length == 0) return;

        var elegido = await Shell.Current.DisplayActionSheetAsync(
            $"{fila.Titulo}\nEstado actual: {fila.EstadoTexto}", "Cancelar", null,
            opciones.Select(o => o.Item1).ToArray());

        var cambio = opciones.FirstOrDefault(o => o.Item1 == elegido);
        if (cambio.Item1 is null) return;   // canceló

        if (cambio.Item2 == Competicion.EstadoCompeticiones.Finalizada)
        {
            var confirmado = await Shell.Current.DisplayAlertAsync(
                "Finalizar competición",
                "Una competición finalizada ya no se puede modificar ni reabrir.\n\n¿Continuar?",
                "Finalizar", "Cancelar");
            if (!confirmado) return;
        }

        await EjecutarAsync(() => _servicio.CambiarEstadoAsync(fila.Id, cambio.Item2));
    }

    // ---------------- Tiradas: solicitudes, tandas, puestos y puntuaciones ----------------

    private async Task AbrirTiradasAsync(CompeticionAdminFila fila)
    {
        if (!_authState.EsCoordinador || Ocupado) return;

        try
        {
            await Shell.Current.GoToAsync($"gestion-tiradas?id={fila.Id}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
            AvisoError = $"No se han podido abrir las tiradas ({ex.GetType().Name}: {ex.Message})";
        }
    }

    // ---------------- Eliminar ----------------

    private async Task EliminarAsync(CompeticionAdminFila fila)
    {
        if (!_authState.EsCoordinador || Ocupado) return;

        var confirmado = await Shell.Current.DisplayAlertAsync(
            "Eliminar competición",
            $"{fila.Titulo}\n\nSe eliminará definitivamente. No se puede hacer si tiene tiradas o solicitudes.\n\n¿Continuar?",
            "Eliminar", "Cancelar");

        if (!confirmado) return;

        await EjecutarAsync(() => _servicio.EliminarAsync(fila.Id));
    }

    private async Task EjecutarAsync(Func<Task<ResultadoCompeticion>> accion)
    {
        Aviso = AvisoError = string.Empty;
        try
        {
            Ocupado = true;
            var resultado = await accion();

            if (resultado.Correcto) Aviso = resultado.Mensaje;
            else AvisoError = resultado.Mensaje;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
            AvisoError = $"No se ha podido completar la operación ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }

        await CargarAsync();
    }

    // ---------------- Inscribir deportista ----------------

    private async Task InscribirAsync(CompeticionAdminFila fila)
    {
        if (!_authState.EsCoordinador) return;

        Aviso = AvisoError = string.Empty;
        try
        {
            _candidatos = await _servicio.ObtenerCandidatosAsync(fila.Id);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
            AvisoError = $"No se ha podido abrir la inscripción ({ex.GetType().Name}: {ex.Message})";
            return;
        }

        _competicionInscripcion = fila.Id;
        TituloInscripcion = fila.Titulo;
        TandaTexto = "1";
        PuestoTexto = string.Empty;
        MensajeError = string.Empty;
        FiltroCandidatos = string.Empty;
        FiltrarCandidatos();
        Modo = ModoCompeticiones.Inscripcion;
    }

    private void FiltrarCandidatos()
    {
        var terminos = FiltroCandidatos.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        _candidatosVisibles = _candidatos
            .Where(c => terminos.All(t => c.Nombre.Contains(t, StringComparison.CurrentCultureIgnoreCase)))
            .ToList();

        OpcionesCandidatos = _candidatosVisibles.Select(c => $"{c.Nombre} ({c.Categoria})").ToList();
        IndiceCandidato = _candidatosVisibles.Count > 0 ? 0 : -1;

        AvisoCandidatos = _candidatos.Count == 0
            ? "No hay deportistas disponibles: todos están ya inscritos, dados de baja o son el árbitro."
            : _candidatosVisibles.Count == 0 ? "Ningún deportista coincide con el filtro." : string.Empty;
    }

    [RelayCommand]
    private async Task GuardarInscripcionAsync()
    {
        if (Ocupado) return;

        MensajeError = string.Empty;

        if (!_authState.EsCoordinador)
        {
            MensajeError = "Solo los perfiles Coordinador y Director pueden inscribir deportistas.";
            return;
        }

        if (IndiceCandidato < 0 || IndiceCandidato >= _candidatosVisibles.Count)
        {
            MensajeError = "Elige el deportista.";
            return;
        }

        if (!int.TryParse(TandaTexto.Trim(), out var tanda) || !int.TryParse(PuestoTexto.Trim(), out var puesto))
        {
            MensajeError = "Indica la tanda y el puesto como números.";
            return;
        }

        try
        {
            Ocupado = true;
            var resultado = await _servicio.InscribirAsync(
                _competicionInscripcion, _candidatosVisibles[IndiceCandidato].DeportistaId, tanda, puesto);

            if (!resultado.Correcto)
            {
                MensajeError = resultado.Mensaje;
                return;
            }

            Modo = ModoCompeticiones.Lista;
            Aviso = resultado.Mensaje;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
            MensajeError = $"No se ha podido inscribir ({ex.GetType().Name}: {ex.Message})";
            return;
        }
        finally
        {
            Ocupado = false;
        }

        await CargarAsync();
    }
}
