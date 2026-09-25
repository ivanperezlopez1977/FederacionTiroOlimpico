using Bogus;
using FederacionTiroOlimpicoModelo;
using System.Text.Json;

namespace FederacionTiroOlimpicoEntity
{
    public static class DbSeeder
    {
        public static void Seed(FederacionTiroOlimpicoContexto context)
        {
            if (context.IntegranteDB.Any()) return;

            var integranteFaker = new Faker<Integrante>()
                .RuleFor(i => i.Id, f => Guid.NewGuid())
                .RuleFor(i => i.Nombre, f => f.Name.FirstName())
                .RuleFor(i => i.Apellidos, f => f.Name.LastName())
                .RuleFor(i => i.FechaNacimiento, f => f.Date.Past(30, DateTime.Now.AddYears(-18)))
                .RuleFor(i => i.Direccion, f => f.Address.FullAddress())
                .RuleFor(i => i.Telefono, f => f.Phone.PhoneNumber())
                .RuleFor(i => i.Email, f => f.Internet.Email());

            var integrantes = integranteFaker.Generate(30);
            context.IntegranteDB?.AddRange(integrantes);
            context.SaveChanges();

            var integrantesBarajados = integrantes.OrderBy(_ => Guid.NewGuid()).ToList();
            var integrantesDeportistas = integrantesBarajados.Take(20).ToList();
            var integrantesArbitros = integrantesBarajados.Skip(20).Take(10).ToList();

            var rutaJson = Path.Combine(AppContext.BaseDirectory, "", ".\\modalidades.json");
            var json = File.ReadAllText(rutaJson);
            var modalidadesJson = JsonSerializer.Deserialize<List<ModalidadSeedDto>>(json);

            var modalidades = modalidadesJson?.Select(m => new Modalidad
            {
                Id = Guid.NewGuid(),
                Nombre = m.Nombre,
                Descripcion = m.Descripcion,
                TipoArma = m.TipoArma,
                Olimpica = m.Olimpica
            }).ToList();

            context.ModalidadDB?.AddRange(modalidades);
            context.SaveChanges();

            var faker = new Faker();
            var deportistas = integrantesDeportistas.Select(integrante => new Deportista
            {
                Id = Guid.NewGuid(),
                IntegranteId = integrante.Id,
                Categoria = faker.PickRandom<Deportista.CategoriaDeportiva>()
            }).ToList();

            context.DeportistaDB?.AddRange(deportistas);
            context.SaveChanges();

            var arbitros = integrantesArbitros.Select(integrante => new Arbitro
            {
                Id = Guid.NewGuid(),
                IntegranteId = integrante.Id
            }).ToList();

            context.ArbitroDB?.AddRange(arbitros);
            context.SaveChanges();

            var competicionFaker = new Faker<Competicion>()
                .RuleFor(c => c.Id, f => Guid.NewGuid())
                .RuleFor(c => c.Fecha, f => f.Date.Future())
                .RuleFor(c => c.ModalidadId, f => f.PickRandom(modalidades).Id);

            var competiciones = competicionFaker.Generate(10);
            context.CompeticionDB?.AddRange(competiciones);
            context.SaveChanges();

            var inscripcionFaker = new Faker<Inscripcion>()
                .RuleFor(i => i.Id, f => Guid.NewGuid())
                .RuleFor(i => i.CompeticionId, f => f.PickRandom(competiciones).Id)
                .RuleFor(i => i.DeportistaId, f => f.PickRandom(deportistas).Id);

            var inscripciones = inscripcionFaker.Generate(20);
            context.InscripcionDB?.AddRange(inscripciones);
            context.SaveChanges();

            var competicionesParaArbitraje = competiciones.OrderBy(_ => Guid.NewGuid()).Take(10).ToList();

            var arbitrajes = competicionesParaArbitraje.Select(competicion => new Arbitraje
            {
                Id = Guid.NewGuid(),
                CompeticionId = competicion.Id,
                ArbitroId = faker.PickRandom(arbitros).Id // un árbitro puede arbitrar varias competiciones
            }).ToList();

            context.ArbitrajeDB?.AddRange(arbitrajes);
            context.SaveChanges();
        }
    }

    public class ModalidadSeedDto
    {
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public string TipoArma { get; set; }
        public bool Olimpica { get; set; }
    }
}