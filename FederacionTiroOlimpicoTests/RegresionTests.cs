using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoMaui.ViewModels;
using FederacionTiroOlimpicoModelo;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace FederacionTiroOlimpicoTests;

public sealed class RegresionTests : IDisposable
{
    private const string Clave = "clave-de-prueba";

    private readonly SqliteConnection _conexion = new("Data Source=:memory:");
    private readonly DbContextOptions<FederacionTiroOlimpicoContexto> _opciones;
    private readonly Modalidad _modalidad = new() { Nombre = "Pistola" };
    private readonly Integrante _ana = NuevoIntegrante("ana");
    private readonly Integrante _luis = NuevoIntegrante("luis");
    private readonly Deportista _deportista;
    private readonly Arbitro _arbitro;

    public RegresionTests()
    {
        _conexion.Open();
        _opciones = new DbContextOptionsBuilder<FederacionTiroOlimpicoContexto>().UseSqlite(_conexion).Options;
        _deportista = new Deportista { IntegranteId = _ana.Id, Categoria = Deportista.CategoriaDeportiva.Veterano };
        _arbitro = new Arbitro { IntegranteId = _luis.Id };

        using var db = Db();
        db.Database.EnsureCreated();
        db.AddRange(_modalidad, _ana, _luis, _deportista, _arbitro);
        db.SaveChanges();
    }

    public void Dispose() => _conexion.Dispose();

    private FederacionTiroOlimpicoContexto Db() => new(_opciones);
    private GestionTiradasService Tiradas() => new(Db());

    private static Integrante NuevoIntegrante(string usuario)
    {
        var i = new Integrante { Nombre = usuario, Apellidos = "Prueba", Usuario = usuario, FechaAlta = DateTime.Today };
        i.EstablecerPassword(Clave);
        return i;
    }

    private Competicion CrearCompeticion(int dias = 30, Competicion.EstadoCompeticiones estado = default)
    {
        var c = new Competicion { FechaCompeticion = DateTime.Today.AddDays(dias), ModalidadId = _modalidad.Id, Estado = estado };
        using var db = Db();
        db.Add(c);
        db.SaveChanges();
        return c;
    }

    private Tirada CrearTirada(Competicion c, bool admitido = true, int puntuacion = 0)
    {
        var t = new Tirada
        {
            CompeticionId = c.Id, DeportistaId = _deportista.Id,
            Admitido = admitido, Tanda = 1, Puesto = 1, Puntuacion = puntuacion
        };
        using var db = Db();
        db.Add(t);
        db.SaveChanges();
        return t;
    }

    [Fact]
    public void La_fecha_limite_sobrevive_a_la_lectura_de_la_base_de_datos()
    {
        CrearCompeticion(30);
        using var db = Db();
        Assert.Equal(DateTime.Today.AddDays(23), db.CompeticionDB.Single().FechaLimite);
    }

    [Theory]
    [InlineData(30, true)]
    [InlineData(7, true)]
    [InlineData(6, false)]
    public async Task La_solicitud_respeta_el_plazo(int dias, bool esperado)
    {
        var c = CrearCompeticion(dias);
        Assert.Equal(esperado ? 1 : 0, (await new SolicitudAltaService(Db()).ObtenerDisponiblesAsync(_ana.Id))!.Count);
        Assert.Equal(esperado, (await new SolicitudAltaService(Db()).SolicitarAsync(_ana.Id, c.Id)).Correcto);
    }

    [Theory]
    [InlineData(30, true)]
    [InlineData(6, false)]
    public async Task La_inscripcion_respeta_el_plazo(int dias, bool esperado)
    {
        var c = CrearCompeticion(dias);
        Assert.Equal(esperado, (await new GestionCompeticionesService(Db()).InscribirAsync(c.Id, _deportista.Id, 1, 1)).Correcto);
    }

    [Fact]
    public async Task No_se_puede_solicitar_dos_veces()
    {
        var c = CrearCompeticion();
        var servicio = new SolicitudAltaService(Db());
        Assert.True((await servicio.SolicitarAsync(_ana.Id, c.Id)).Correcto);
        Assert.False((await servicio.SolicitarAsync(_ana.Id, c.Id)).Correcto);
    }

    [Fact]
    public async Task El_login_ve_el_cambio_de_password_aunque_reutilice_el_contexto()
    {
        var login = new AuthService(Db());
        Assert.NotNull(await login.LoginAsync("ana", Clave));
        Assert.True((await new CambioPasswordService(Db()).CambiarAsync(_ana.Id, Clave, "otra-clave-123")).Correcto);
        Assert.Null(await login.LoginAsync("ana", Clave));
        Assert.NotNull(await login.LoginAsync("ana", "otra-clave-123"));
    }

    [Fact]
    public async Task El_cambio_de_password_ve_un_restablecimiento_externo()
    {
        var servicio = new CambioPasswordService(Db());
        Assert.True((await servicio.CambiarAsync(_ana.Id, Clave, "segunda-clave")).Correcto);
        using (var db = Db())
        {
            db.IntegranteDB.Single(i => i.Id == _ana.Id).EstablecerPassword("restablecida");
            db.SaveChanges();
        }
        Assert.False((await servicio.CambiarAsync(_ana.Id, "segunda-clave", "tercera-clave")).Correcto);
    }

    [Fact]
    public async Task El_login_carga_la_categoria()
        => Assert.Equal(_deportista.Categoria, (await new AuthService(Db()).LoginAsync("ana", Clave))!.Deportista?.Categoria);

    [Fact]
    public void La_informacion_personal_cambia_con_la_sesion()
    {
        var sesion = new AuthState { IntegranteActual = _ana };
        var vm = new InformacionPersonalViewModel(sesion);
        vm.Cargar();
        Assert.Equal("ana", vm.Nombre);

        sesion.IntegranteActual = _luis;
        vm.Cargar();
        Assert.Equal("luis", vm.Nombre);
    }

    [Fact]
    public async Task Una_competicion_finalizada_no_admite_cambios()
    {
        var c = CrearCompeticion(estado: Competicion.EstadoCompeticiones.Finalizada);
        Assert.False((await Tiradas().AsignarArbitroAsync(c.Id, _arbitro.Id)).Correcto);
        Assert.False((await new GestionCompeticionesService(Db()).EliminarAsync(c.Id)).Correcto);

        var t = CrearTirada(c, admitido: false);
        Assert.False((await Tiradas().GuardarAsync(t.Id, true, 1, 1, 10)).Correcto);
        Assert.False((await Tiradas().RechazarAsync(t.Id)).Correcto);
    }

    [Theory]
    [InlineData(null, 1200, true)]
    [InlineData(null, 1201, false)]
    [InlineData(600, 600, true)]
    [InlineData(600, 601, false)]
    public async Task La_puntuacion_tiene_tope(int? maximo, int puntos, bool esperado)
    {
        using (var db = Db())
        {
            db.ModalidadDB.Single().PuntuacionMaxima = maximo;
            db.SaveChanges();
        }
        var t = CrearTirada(CrearCompeticion());
        Assert.Equal(esperado, (await Tiradas().GuardarAsync(t.Id, true, 1, 1, puntos)).Correcto);
    }

    [Theory]
    [InlineData(30, 500)]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    public async Task No_se_puede_quitar_la_admision_a_un_resultado(int dias, int puntos)
    {
        var t = CrearTirada(CrearCompeticion(dias), puntuacion: puntos);
        Assert.False((await Tiradas().GuardarAsync(t.Id, false, 1, 1, 0)).Correcto);
    }

    [Fact]
    public async Task Se_puede_corregir_una_admision_sin_resultado_y_rechazarla()
    {
        var t = CrearTirada(CrearCompeticion());
        Assert.True((await Tiradas().GuardarAsync(t.Id, false, 1, 1, 0)).Correcto);
        Assert.True((await Tiradas().RechazarAsync(t.Id)).Correcto);
    }

    [Fact]
    public async Task Una_solicitud_no_puede_recibir_puntuacion()
    {
        var t = CrearTirada(CrearCompeticion(), admitido: false);
        Assert.False((await Tiradas().GuardarAsync(t.Id, false, 0, 0, 10)).Correcto);
    }

    [Fact]
    public async Task No_se_rechaza_una_tirada_con_puntuacion()
    {
        var t = CrearTirada(CrearCompeticion(), admitido: false, puntuacion: 300);
        Assert.False((await Tiradas().RechazarAsync(t.Id)).Correcto);
    }

    private void CrearDeportistas(Competicion c, int admitidos, int pendientes)
    {
        using var db = Db();
        for (var i = 0; i < admitidos + pendientes; i++)
        {
            var integrante = NuevoIntegrante($"tirador{i}");
            var deportista = new Deportista { IntegranteId = integrante.Id, Categoria = Deportista.CategoriaDeportiva.Veterano };
            db.AddRange(integrante, deportista, new Tirada
            {
                CompeticionId = c.Id, DeportistaId = deportista.Id, Admitido = i < admitidos
            });
        }
        db.SaveChanges();
    }

    [Theory]
    [InlineData(45, 0, 40, false, 2, 23)]   // 45 tiradores, 40 puestos: 2 tandas de 23 y 22
    [InlineData(10, 5, 40, true, 1, 15)]    // las solicitudes pendientes también entran
    [InlineData(10, 5, 4, false, 3, 4)]     // solo admitidos: 10 en 3 tandas de 4, 3 y 3
    public async Task La_distribucion_automatica_reparte_sin_repetir_puestos(
        int admitidos, int pendientes, int puestos, bool incluirPendientes, int tandas, int maxPorTanda)
    {
        var c = CrearCompeticion();
        CrearDeportistas(c, admitidos, pendientes);

        var resultado = await Tiradas().DistribuirAsync(c.Id, puestos, incluirPendientes);
        Assert.True(resultado.Correcto, resultado.Mensaje);

        using var db = Db();
        var tiradas = db.Set<Tirada>().Where(t => t.CompeticionId == c.Id).ToList();
        var colocadas = tiradas.Where(t => t.Admitido).ToList();

        Assert.Equal(admitidos + (incluirPendientes ? pendientes : 0), colocadas.Count);
        Assert.Equal(colocadas.Count, colocadas.Select(t => (t.Tanda, t.Puesto)).Distinct().Count());
        Assert.Equal(tandas, colocadas.Max(t => t.Tanda));
        Assert.All(colocadas, t => Assert.InRange(t.Puesto, 1, maxPorTanda));
        Assert.All(colocadas.GroupBy(t => t.Tanda),
            g => Assert.Equal(Enumerable.Range(1, g.Count()), g.Select(t => t.Puesto).OrderBy(p => p)));
        var tamanos = colocadas.GroupBy(t => t.Tanda).Select(g => g.Count()).ToList();
        Assert.True(tamanos.Max() - tamanos.Min() <= 1, "Las tandas deben quedar equilibradas");
    }

    [Fact]
    public async Task No_se_distribuye_si_ya_hay_puntuaciones_o_esta_finalizada()
    {
        var conResultado = CrearCompeticion();
        CrearTirada(conResultado, puntuacion: 500);
        Assert.False((await Tiradas().DistribuirAsync(conResultado.Id, 40, false)).Correcto);

        var finalizada = CrearCompeticion(estado: Competicion.EstadoCompeticiones.Finalizada);
        CrearTirada(finalizada);
        Assert.False((await Tiradas().DistribuirAsync(finalizada.Id, 40, false)).Correcto);

        var vacia = CrearCompeticion();
        Assert.False((await Tiradas().DistribuirAsync(vacia.Id, 40, false)).Correcto);
        Assert.False((await Tiradas().DistribuirAsync(vacia.Id, 41, false)).Correcto);
    }

    [Fact]
    public void El_usuario_es_unico()
    {
        using var db = Db();
        db.Add(NuevoIntegrante("ana"));
        Assert.Throws<DbUpdateException>(() => db.SaveChanges());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void El_borrado_no_arrastra_tiradas(bool competicion)
    {
        var c = CrearCompeticion();
        CrearTirada(c);
        using var db = Db();
        db.Remove(competicion ? db.CompeticionDB.Single() : (object)db.DeportistaDB.Single());
        Assert.Throws<DbUpdateException>(() => db.SaveChanges());
    }

    [Theory]
    [InlineData("Host", "servidor-a")]
    [InlineData("HostAndroid", "servidor-b")]
    public void La_conexion_usa_el_host_y_escapa_la_password(string clave, string esperado)
    {
        var cadena = new MySqlConnector.MySqlConnectionStringBuilder(
            ConfiguracionBaseDatos.CadenaConexion(Configuracion(), clave));
        Assert.Equal(esperado, cadena.Server);
        Assert.Equal("a;b=c", cadena.Password);
    }

    [Fact]
    public void El_modelo_no_tiene_cambios_sin_migrar()
    {
        var opciones = new DbContextOptionsBuilder<FederacionTiroOlimpicoContexto>();
        opciones.UsarMySql(Configuracion()); // no abre conexión
        using var db = new FederacionTiroOlimpicoContexto(opciones.Options);
        Assert.False(db.Database.HasPendingModelChanges());
    }

    private static IConfiguration Configuracion() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Host"] = "servidor-a",
            ["ConnectionStrings:HostAndroid"] = "servidor-b",
            ["ConnectionStrings:Port"] = "3306",
            ["ConnectionStrings:Database"] = "db",
            ["ConnectionStrings:User"] = "app",
            ["ConnectionStrings:Password"] = "a;b=c",
            ["ConnectionStrings:ServerVersion"] = "8.0.36"
        })
        .Build();
}
