using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoModelo;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoTests;

public sealed class EstadisticasTests : IDisposable
{
    private readonly SqliteConnection _conexion = new("Data Source=:memory:");
    private readonly FederacionTiroOlimpicoContexto _db;

    public EstadisticasTests()
    {
        _conexion.Open();
        _db = new(new DbContextOptionsBuilder<FederacionTiroOlimpicoContexto>().UseSqlite(_conexion).Options);
        _db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _db.Dispose();
        _conexion.Dispose();
    }

    private Deportista NuevoDeportista(string usuario, Deportista.CategoriaDeportiva categoria, bool baja = false)
    {
        var i = new Integrante
        {
            Nombre = usuario, Apellidos = "Prueba", Usuario = usuario, Password = "sin-uso",
            FechaAlta = DateTime.Today, FechaBaja = baja ? DateTime.Today : null
        };
        var d = new Deportista { IntegranteId = i.Id, Categoria = categoria };
        _db.AddRange(i, d);
        return d;
    }

    private Competicion NuevaCompeticion(Modalidad modalidad)
    {
        var c = new Competicion { ModalidadId = modalidad.Id, FechaCompeticion = DateTime.Today.AddDays(30) };
        _db.Add(c);
        return c;
    }

    private void Tirada(Deportista d, Competicion c, bool admitido = true)
        => _db.Add(new Tirada { DeportistaId = d.Id, CompeticionId = c.Id, Admitido = admitido });

    [Fact]
    public async Task Sin_datos_todo_es_cero()
    {
        var e = await new EstadisticasService(_db).ObtenerAsync();

        Assert.Equal(0, e.Deportistas);
        Assert.Equal(new[] { 0, 0, 0, 0, 0 }, e.PorNumeroDeCompeticiones);
        Assert.Empty(e.PorModalidad);
        Assert.All(e.PorCategoria.Values, v => Assert.Equal(0, v));
    }

    [Fact]
    public async Task No_cuenta_bajas_ni_solicitudes_ni_repetidas()
    {
        var pistola = new Modalidad { Nombre = "Pistola" };
        var carabina = new Modalidad { Nombre = "Carabina" };
        _db.AddRange(pistola, carabina);

        var muchas = NuevoDeportista("muchas", Deportista.CategoriaDeportiva.Senior);
        var una = NuevoDeportista("una", Deportista.CategoriaDeportiva.Senior);
        var pendiente = NuevoDeportista("pendiente", Deportista.CategoriaDeportiva.Junior);
        var baja = NuevoDeportista("baja", Deportista.CategoriaDeportiva.Veterano, baja: true);

        var competiciones = Enumerable.Range(0, 5).Select(_ => NuevaCompeticion(pistola)).ToList();
        var otra = NuevaCompeticion(carabina);

        competiciones.ForEach(c => Tirada(muchas, c));
        Tirada(muchas, competiciones[0]);   // repetida
        Tirada(una, otra);
        Tirada(pendiente, otra, admitido: false);
        Tirada(baja, otra);
        _db.SaveChanges();

        var e = await new EstadisticasService(_db).ObtenerAsync();

        Assert.Equal(3, e.Deportistas);
        Assert.Equal(2, e.ConInscripcion);
        Assert.Equal(6, e.Inscripciones);
        Assert.Equal(0, e.PorCategoria[Deportista.CategoriaDeportiva.Veterano]);
        Assert.Equal(2, e.PorCategoria[Deportista.CategoriaDeportiva.Senior]);
        Assert.Equal(new[] { 1, 1, 0, 0, 1 }, e.PorNumeroDeCompeticiones);
        Assert.Equal(new[] { new ValorEstadistica("Carabina", 1), new ValorEstadistica("Pistola", 1) }, e.PorModalidad);
    }

    [Fact]
    public async Task Las_estadisticas_personales_separan_modalidades_y_comparan_con_la_federacion()
    {
        var pistola = new Modalidad { Nombre = "Pistola", PuntuacionMaxima = 600 };
        var carabina = new Modalidad { Nombre = "Carabina" };
        _db.AddRange(pistola, carabina);

        var yo = NuevoDeportista("yo", Deportista.CategoriaDeportiva.Senior);
        var otro = NuevoDeportista("otro", Deportista.CategoriaDeportiva.Senior);

        void Puntuar(Deportista d, Modalidad m, int dias, int puntos, bool admitido = true)
        {
            var c = new Competicion { ModalidadId = m.Id, FechaCompeticion = DateTime.Today.AddDays(dias) };
            _db.Add(c);
            _db.Add(new Tirada { DeportistaId = d.Id, CompeticionId = c.Id, Admitido = admitido, Puntuacion = puntos });
        }

        Puntuar(yo, pistola, 20, 550);
        Puntuar(yo, pistola, 10, 500);       // más antigua: debe salir primero
        Puntuar(yo, carabina, 5, 300);
        Puntuar(yo, carabina, 30, 0);        // admitida sin puntuar
        Puntuar(yo, pistola, 40, 590, admitido: false);
        Puntuar(otro, pistola, 15, 470);
        _db.SaveChanges();

        var e = await new EstadisticasPersonalesService(_db).ObtenerAsync(_db.DeportistaDB.Single(d => d.Id == yo.Id).IntegranteId);

        Assert.NotNull(e);
        Assert.Equal(4, e.Competiciones);
        Assert.Equal(3, e.TiradasPuntuadas);
        Assert.Equal(1, e.PendientesDePuntuar);

        var p = e.PorModalidad[0];
        Assert.Equal("Pistola", p.Modalidad);
        Assert.Equal(600, p.PuntuacionMaxima);
        Assert.Equal(new[] { 500, 550 }, p.Tiradas.Select(t => t.Puntuacion));
        Assert.Equal(3, p.TiradasFederacion);
        Assert.Equal((500 + 550 + 470) / 3.0, p.MediaFederacion!.Value, 6);

        Assert.Equal("Carabina", e.PorModalidad[1].Modalidad);
        Assert.Single(e.PorModalidad[1].Tiradas);
    }

    [Fact]
    public async Task Sin_ficha_de_deportista_no_hay_estadisticas_personales()
        => Assert.Null(await new EstadisticasPersonalesService(_db).ObtenerAsync(Guid.NewGuid()));
}
