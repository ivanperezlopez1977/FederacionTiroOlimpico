using Bogus;
using FederacionTiroOlimpicoModelo;
using System.Text.Json;

namespace FederacionTiroOlimpicoEntity
{
    public static class DbSeeder
    {
        // Plantilla mínima: un director, un coordinador y tres deportistas.
        private static readonly Integrante.Perfil[] Perfiles =
        [
            Integrante.Perfil.Director,
            Integrante.Perfil.Coordinador,
            Integrante.Perfil.Deportista,
            Integrante.Perfil.Deportista,
            Integrante.Perfil.Deportista
        ];

        public static void Seed(FederacionTiroOlimpicoContexto context)
        {
            if (context.IntegranteDB.Any())
                return;

            // Generar datos de prueba para Integrantes
            var integranteFaker = new Faker<Integrante>()
                .RuleFor(i => i.Id, f => Guid.NewGuid())
                .RuleFor(i => i.Nombre, f => f.Name.FirstName())
                .RuleFor(i => i.FechaAlta, f => f.Date.Past(5))
                .RuleFor(i => i.Apellidos, f => f.Name.LastName())
                .RuleFor(i => i.FechaNacimiento, f => f.Date.Past(30, DateTime.Now.AddYears(-18)))
                .RuleFor(i => i.Direccion, f => f.Address.FullAddress())
                .RuleFor(i => i.Telefono, f => f.Phone.PhoneNumber())
                .RuleFor(i => i.Email, f => f.Internet.Email());

            var integrantes = integranteFaker.Generate(Perfiles.Length);

            // Usuarios: usuario-Director-0, usuario-Coordinador-0, usuario-Deportista-0..2
            var contadores = new Dictionary<Integrante.Perfil, int>();
            for (var i = 0; i < integrantes.Count; i++)
            {
                var perfil = Perfiles[i];
                var n = contadores.GetValueOrDefault(perfil);
                contadores[perfil] = n + 1;

                integrantes[i].PerfilUsuario = perfil;
                integrantes[i].Usuario = $"usuario-{perfil}-{n}";
                integrantes[i].EstablecerPassword("1234");
            }

            context.IntegranteDB?.AddRange(integrantes);
            context.SaveChanges();

            var rutaJson = Path.Combine(AppContext.BaseDirectory, "", ".\\modalidades.json");
            var json = File.ReadAllText(rutaJson);

            var modalidadesJson = JsonSerializer.Deserialize<List<ModalidadSeed>>(json);

            // Crear instancias de Modalidad a partir de los datos del JSON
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

            // Ficha de deportista para todos: en la aplicación, todo integrante es además deportista
            // (GestionIntegrantesService crea la ficha al dar de alta). Así pueden inscribirse a mano.
            var faker = new Faker();
            var deportistas = integrantes.Select(integrante => new Deportista
            {
                Id = Guid.NewGuid(),
                IntegranteId = integrante.Id,
                Categoria = faker.PickRandom<Deportista.CategoriaDeportiva>()
            }).ToList();

            context.DeportistaDB?.AddRange(deportistas);
            context.SaveChanges();

            // Competiciones futuras y abiertas, sin árbitro ni tiradas: las inscripciones se hacen a mano
            var competicionFaker = new Faker<Competicion>()
                .RuleFor(c => c.Id, f => Guid.NewGuid())
                // Al menos dos semanas vista: el plazo de inscripción (7 días antes) sigue abierto
                .RuleFor(c => c.FechaCompeticion, f => DateTime.Today.AddDays(f.Random.Int(14, 180)))
                .RuleFor(c => c.Tipo, f => f.PickRandom<Competicion.TipoCompeticiones>())
                .RuleFor(c => c.ModalidadId, f => f.PickRandom(modalidades).Id);

            var competiciones = competicionFaker.Generate(10);
            context.CompeticionDB?.AddRange(competiciones);
            context.SaveChanges();
        }
    }

    public class ModalidadSeed
    {
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public string TipoArma { get; set; }
        public bool Olimpica { get; set; }
    }
}
