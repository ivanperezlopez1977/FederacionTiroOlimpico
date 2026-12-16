using System.Collections.ObjectModel;
using System.Net.Mail;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.ViewModels;

public partial class IntegranteFila : ObservableObject
{
    public Guid Id { get; }
    public string NombreCompleto { get; }
    public string Detalle { get; }
    public bool EstaDeBaja { get; }
    public string EstadoBaja { get; }
    public bool PuedeDarBaja { get; }
    public byte[]? Foto { get; }
    public string NombreAvatar { get; }

    public IRelayCommand EditarCommand { get; }
    public IRelayCommand BajaCommand { get; }
    public IRelayCommand ReactivarCommand { get; }

    public IntegranteFila(
        IntegranteResumen r, bool esUsuarioActual,
        Func<IntegranteFila, Task> editar, Func<IntegranteFila, Task> baja, Func<IntegranteFila, Task> reactivar)
    {
        Id = r.Id;
        NombreCompleto = $"{r.Apellidos}, {r.Nombre}";
        Detalle = r.Categoria is null
            ? $"{r.Perfil} · {r.Usuario}"
            : $"{r.Perfil} · {r.Categoria} · {r.Usuario}";
        EstaDeBaja = r.FechaBaja is not null;
        EstadoBaja = r.FechaBaja is { } f ? $"Baja desde el {f:dd/MM/yyyy}" : string.Empty;
        PuedeDarBaja = !EstaDeBaja && !esUsuarioActual;
        Foto = r.Foto;
        NombreAvatar = $"{r.Nombre} {r.Apellidos}";

        EditarCommand = new AsyncRelayCommand(() => editar(this));
        BajaCommand = new AsyncRelayCommand(() => baja(this));
        ReactivarCommand = new AsyncRelayCommand(() => reactivar(this));
    }
}

public partial class GestionIntegrantesViewModel : ObservableObject
{
    private const int LongitudMinimaPassword = 8;
    private const int LongitudMaximaPassword = 72;   // BCrypt solo usa los primeros 72 bytes

    // La foto se reduce antes de guardarla: un retrato de 600 px en JPEG ocupa unas decenas de KB
    private const int LadoMaximoFoto = 600;
    private const int CalidadFoto = 80;
    private const int TamanoMaximoFoto = 2 * 1024 * 1024;   // red de seguridad si la plataforma no reduce

    // El orden de estas listas es el de los selectores de la pantalla
    private static readonly Integrante.Perfil[] PerfilesDisponibles =
        [Integrante.Perfil.Deportista, Integrante.Perfil.Coordinador, Integrante.Perfil.Director];

    private static readonly Deportista.CategoriaDeportiva[] CategoriasDisponibles =
        [Deportista.CategoriaDeportiva.Junior, Deportista.CategoriaDeportiva.Senior, Deportista.CategoriaDeportiva.Veterano];

    private readonly IGestionIntegrantesService _servicio;
    private readonly AuthState _authState;
    private CancellationTokenSource? _retardoBusqueda;

    public IReadOnlyList<string> Perfiles { get; } = ["Deportista", "Coordinador", "Director"];
    public IReadOnlyList<string> Categorias { get; } = ["Junior", "Senior", "Veterano"];

    public DateTime FechaMinima { get; } = new(1900, 1, 1);
    public DateTime FechaMaxima => DateTime.Today;

    // ---- Listado ----
    [ObservableProperty] private ObservableCollection<IntegranteFila> integrantes = [];
    [ObservableProperty] private string busqueda = string.Empty;
    [ObservableProperty] private bool incluirBajas;
    [ObservableProperty] private string mensaje = string.Empty;   // "Cargando…", "sin resultados", errores de carga
    [ObservableProperty] private string aviso = string.Empty;     // resultado de la última acción
    [ObservableProperty] private string avisoError = string.Empty;

    // ---- Formulario ----
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EnLista))]
    private bool enFormulario;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsEdicion))]
    [NotifyPropertyChangedFor(nameof(TituloFormulario))]
    [NotifyPropertyChangedFor(nameof(TextoGuardar))]
    [NotifyPropertyChangedFor(nameof(EtiquetaPassword))]
    [NotifyPropertyChangedFor(nameof(AyudaPassword))]
    [NotifyPropertyChangedFor(nameof(PerfilEditable))]
    private Guid? idEdicion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NombreAvatar))]
    private string nombre = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NombreAvatar))]
    private string apellidos = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneFoto))]
    private byte[]? foto;

    [ObservableProperty] private DateTime fechaNacimiento = new(2000, 1, 1);
    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string telefono = string.Empty;
    [ObservableProperty] private string direccion = string.Empty;

    [ObservableProperty] private string usuario = string.Empty;
    [ObservableProperty] private string password = string.Empty;
    [ObservableProperty] private string passwordConfirmacion = string.Empty;
    [ObservableProperty] private int indicePerfil;        // 0 = Deportista
    [ObservableProperty] private int indiceCategoria;     // 0 = Junior

    [ObservableProperty] private string mensajeError = string.Empty;
    [ObservableProperty] private bool ocupado;
    [ObservableProperty] private bool tienePermiso = true;

    public bool EnLista => !EnFormulario;
    public bool EsEdicion => IdEdicion is not null;
    public string TituloFormulario => EsEdicion ? "Modificar integrante" : "Nuevo integrante";
    public string TextoGuardar => EsEdicion ? "Guardar cambios" : "Dar de alta";
    public string EtiquetaPassword => EsEdicion ? "Nueva contraseña (opcional)" : "Contraseña inicial";
    public string AyudaPassword => EsEdicion
        ? "Déjala en blanco para no cambiarla. Si la rellenas, mínimo 8 caracteres."
        : "Mínimo 8 caracteres. El integrante podrá cambiarla desde «Cambiar contraseña».";

    public string NombreAvatar => $"{Nombre} {Apellidos}";
    public bool TieneFoto => Foto is { Length: > 0 };

    // La cámara solo se ofrece en móvil; en Windows se elige un archivo
    public bool PuedeHacerFoto => SelectorFoto.PuedeHacerFoto;

    // Nadie puede cambiarse a sí mismo el perfil
    public bool PerfilEditable => !(IdEdicion is { } id && id == _authState.IntegranteActual?.Id);

    public GestionIntegrantesViewModel(IGestionIntegrantesService servicio, AuthState authState)
    {
        _servicio = servicio;
        _authState = authState;
    }

    partial void OnBusquedaChanged(string value) => _ = BuscarConRetardoAsync();
    partial void OnIncluirBajasChanged(bool value) => _ = CargarAsync();

    // Se llama desde OnAppearing
    public async Task PrepararAsync()
    {
        TienePermiso = _authState.EsDirector;
        EnFormulario = false;
        Aviso = AvisoError = string.Empty;

        if (TienePermiso)
            await CargarAsync();
    }

    // Espera un momento a que el usuario termine de teclear antes de consultar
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
        if (!_authState.EsDirector) return;

        try
        {
            Ocupado = true;
            var lista = await _servicio.BuscarAsync(Busqueda, IncluirBajas);
            var yo = _authState.IntegranteActual?.Id;

            Integrantes = new ObservableCollection<IntegranteFila>(
                lista.Select(r => new IntegranteFila(r, r.Id == yo, EditarAsync, DarDeBajaAsync, ReactivarAsync)));

            Mensaje = lista.Count == 0
                ? (string.IsNullOrWhiteSpace(Busqueda) ? "Todavía no hay integrantes." : "Ningún integrante coincide con la búsqueda.")
                : string.Empty;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Integrantes] {ex}");
            Mensaje = $"No se ha podido cargar el listado ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }

    // ---------------- Formulario ----------------

    [RelayCommand]
    private void Nuevo()
    {
        if (!_authState.EsDirector) return;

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
        Nombre = Apellidos = Email = Telefono = Direccion = string.Empty;
        Usuario = Password = PasswordConfirmacion = string.Empty;
        FechaNacimiento = new DateTime(2000, 1, 1);
        IndicePerfil = 0;
        IndiceCategoria = 0;
        Foto = null;
        MensajeError = string.Empty;
    }

    // ---------------- Foto ----------------

    [RelayCommand]
    private async Task ElegirFotoAsync()
    {
        MensajeError = string.Empty;
        try
        {
            AsignarFoto(await SelectorFoto.ElegirAsync(LadoMaximoFoto, CalidadFoto));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Integrantes] {ex}");
            RegistrarError(ex);
            MensajeError = $"No se ha podido cargar la foto ({ex.Message})";
        }
    }

    [RelayCommand]
    private async Task HacerFotoAsync()
    {
        if (!PuedeHacerFoto) return;

        MensajeError = string.Empty;
        try
        {
            AsignarFoto(await SelectorFoto.HacerFotoAsync(LadoMaximoFoto, CalidadFoto));
        }
        catch (PermissionException ex)
        {
            // El mensaje indica qué permiso falta (puede ser el de almacenamiento, no el de la cámara)
            System.Diagnostics.Debug.WriteLine($"[Integrantes] {ex}");
            RegistrarError(ex);
            MensajeError = $"La aplicación no tiene los permisos necesarios para hacer la foto. Concédelos en los ajustes del dispositivo. ({ex.Message})";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Integrantes] {ex}");
            MensajeError = $"No se ha podido hacer la foto ({ex.GetType().Name}: {ex.Message})";
        }
    }

    [RelayCommand]
    private void QuitarFoto() => Foto = null;

    // null = el usuario canceló: se deja la foto que hubiera
    // Deja el detalle completo (con la pila) en %TEMP%\FederacionTiroOlimpico-errores.log
    private static void RegistrarError(Exception ex)
    {
        try
        {
            File.AppendAllText(Path.Combine(Path.GetTempPath(), "FederacionTiroOlimpico-errores.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
            // El registro nunca debe romper la pantalla
        }
    }

    private void AsignarFoto(byte[]? bytes)
    {
        if (bytes is null) return;

        if (bytes.Length > TamanoMaximoFoto)
        {
            MensajeError = "La foto es demasiado grande (máximo 2 MB). Elige otra.";
            return;
        }

        Foto = bytes;
    }

    private async Task EditarAsync(IntegranteFila fila)
    {
        if (!_authState.EsDirector) return;

        Aviso = AvisoError = string.Empty;
        try
        {
            var datos = await _servicio.ObtenerAsync(fila.Id);
            if (datos is null)
            {
                AvisoError = "El integrante ya no existe.";
                await CargarAsync();
                return;
            }

            LimpiarFormulario();
            Nombre = datos.Nombre;
            Apellidos = datos.Apellidos;
            FechaNacimiento = datos.FechaNacimiento < FechaMinima ? FechaMinima : datos.FechaNacimiento;
            Email = datos.Email ?? string.Empty;
            Telefono = datos.Telefono ?? string.Empty;
            Direccion = datos.Direccion ?? string.Empty;
            Usuario = datos.Usuario;
            IndicePerfil = Array.IndexOf(PerfilesDisponibles, datos.Perfil);
            IndiceCategoria = Array.IndexOf(CategoriasDisponibles, datos.Categoria);
            Foto = datos.Foto;

            IdEdicion = fila.Id;
            EnFormulario = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Integrantes] {ex}");
            AvisoError = $"No se ha podido abrir el integrante ({ex.GetType().Name}: {ex.Message})";
        }
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (Ocupado) return;

        MensajeError = string.Empty;

        // El botón del menú ya está limitado al Director; esta es la segunda barrera
        if (!_authState.EsDirector)
        {
            MensajeError = "Solo el perfil Director puede gestionar integrantes.";
            return;
        }

        var nombre = Nombre.Trim();
        var apellidos = Apellidos.Trim();
        var usuario = Usuario.Trim();
        var email = Email.Trim();

        if (nombre.Length == 0 || apellidos.Length == 0)
        {
            MensajeError = "Indica el nombre y los apellidos.";
            return;
        }

        if (FechaNacimiento.Date >= DateTime.Today)
        {
            MensajeError = "La fecha de nacimiento debe ser anterior a hoy.";
            return;
        }

        if (email.Length > 0 && !MailAddress.TryCreate(email, out _))
        {
            MensajeError = "El correo electrónico no tiene un formato válido.";
            return;
        }

        if (usuario.Length < 3 || usuario.Any(char.IsWhiteSpace))
        {
            MensajeError = "El usuario debe tener al menos 3 caracteres y no puede llevar espacios.";
            return;
        }

        // Al crear la contraseña es obligatoria; al modificar solo si se quiere cambiar
        var hayPassword = Password.Length > 0 || PasswordConfirmacion.Length > 0;
        if (!EsEdicion || hayPassword)
        {
            if (Password.Length < LongitudMinimaPassword || Password.Length > LongitudMaximaPassword)
            {
                MensajeError = $"La contraseña debe tener entre {LongitudMinimaPassword} y {LongitudMaximaPassword} caracteres.";
                return;
            }

            if (Password != PasswordConfirmacion)
            {
                MensajeError = "La contraseña y su confirmación no coinciden.";
                return;
            }
        }

        if (IndicePerfil < 0 || IndicePerfil >= PerfilesDisponibles.Length
            || IndiceCategoria < 0 || IndiceCategoria >= CategoriasDisponibles.Length)
        {
            MensajeError = "Elige el perfil y la categoría deportiva.";
            return;
        }

        var datos = new DatosIntegrante(
            nombre, apellidos, usuario,
            PerfilesDisponibles[IndicePerfil],
            FechaNacimiento.Date,
            Vacio(Direccion), Vacio(Telefono), Vacio(email),
            CategoriasDisponibles[IndiceCategoria],
            TieneFoto ? Foto : null);

        try
        {
            Ocupado = true;

            var resultado = IdEdicion is { } id
                ? await _servicio.ActualizarAsync(id, datos, hayPassword ? Password : null,
                                                  _authState.IntegranteActual?.Id ?? Guid.Empty)
                : await _servicio.CrearAsync(datos, Password);

            if (!resultado.Correcto)
            {
                MensajeError = resultado.Mensaje;
                return;
            }

            // Si el Director se ha cambiado su propia foto, que se vea ya en «Información personal»
            if (IdEdicion is { } editado && _authState.IntegranteActual is { } actual && actual.Id == editado)
                actual.Foto = datos.Foto;

            EnFormulario = false;
            LimpiarFormulario();
            Aviso = resultado.Mensaje;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Integrantes] {ex}");
            MensajeError = $"No se ha podido guardar ({ex.GetType().Name}: {ex.Message})";
            return;
        }
        finally
        {
            Ocupado = false;
        }

        await CargarAsync();
    }

    // ---------------- Bajas ----------------

    private async Task DarDeBajaAsync(IntegranteFila fila)
    {
        if (!_authState.EsDirector || Ocupado) return;

        var confirmado = await Shell.Current.DisplayAlertAsync(
            "Dar de baja",
            $"{fila.NombreCompleto}\n\nSi no tiene competiciones se eliminará definitivamente de la base de datos. " +
            "Si las tiene, se registrará su baja con la fecha de hoy y se conservará su historial.\n\n¿Continuar?",
            "Dar de baja", "Cancelar");

        if (!confirmado) return;

        await EjecutarAccionAsync(() => _servicio.DarDeBajaAsync(fila.Id, _authState.IntegranteActual?.Id ?? Guid.Empty));
    }

    private async Task ReactivarAsync(IntegranteFila fila)
    {
        if (!_authState.EsDirector || Ocupado) return;

        await EjecutarAccionAsync(() => _servicio.ReactivarAsync(fila.Id));
    }

    private async Task EjecutarAccionAsync(Func<Task<ResultadoIntegrante>> accion)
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
            System.Diagnostics.Debug.WriteLine($"[Integrantes] {ex}");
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
