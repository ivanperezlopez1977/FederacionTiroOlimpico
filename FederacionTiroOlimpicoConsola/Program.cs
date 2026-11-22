// See https://aka.ms/new-console-template for more information

using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;

ConsoleKeyInfo key;

using FederacionTiroOlimpicoContexto contexto = new FederacionTiroOlimpicoContextoFactory().CreateDbContext(args);
contexto.Database.Migrate(); // aplica migraciones pendientes, crea la BD si no existe
DbSeeder.Seed(contexto);

do
{
    Console.Clear();
    Console.WriteLine("Aplicación de test\n");
    Console.WriteLine("Inserte la opción de menú que desee: ");
    Console.WriteLine("1 - Insertar valores en las tablas.");
    Console.WriteLine("2 - Truncar las tablas");
    Console.WriteLine("3 - Seleccionar lista de integrantes");
    Console.WriteLine("Escape - Salir de la ejecución (pulse dos veces para cerrar la ventana)");

    key = Console.ReadKey();
    Console.Write('\n');

    switch (key.KeyChar)
    {
        case '1':
            InsertarValores();
            break;
        case '2':
            TruncarValores();
            break;
        case '3':
            SeleccionarIntegrantes();
            break;
    }
}
while (key.Key != ConsoleKey.Escape);

/// <summary>
/// Inserta valores creados aleatoriamente para pruebas
/// </summary>
void InsertarValores()
{
    try
    {
        Random random = new Random();

        JObject json = JObject.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ValoresTablas", "DatosDePrueba.json")));

        var integrantes = json["integrantes"].ToList();

        Console.WriteLine("Añadiendo integrantes");

        foreach (var i in integrantes)
        {
            Integrante integrante = i.ToObject<Integrante>();
            integrante.FechaAlta = DateTime.Now;
            integrante.EstablecerPassword(integrante.Password); // el JSON la trae sin hash

            if (!contexto.IntegranteDB.Any(x => x.Usuario == integrante.Usuario))
            {
                _ = contexto.IntegranteDB.Add(integrante);
                Console.WriteLine("Nuevo integrante añadido");
            }
        }
        _ = contexto.SaveChanges();

        var modalidades = json["modalidades"].ToList();

        foreach (var m in modalidades)
        {
            Modalidad modalidad = m.ToObject<Modalidad>();

            if (!contexto.ModalidadDB.Any(x => x.Nombre == modalidad.Nombre))
            {
                contexto.ModalidadDB.Add(modalidad);
            }
        }
        _ = contexto.SaveChanges();

        List<Guid> idIntegrantes = contexto.IntegranteDB.Select(x => x.Id).ToList();

        //Deportistas
        var yaDeportistas = contexto.DeportistaDB.Select(x => x.IntegranteId).ToHashSet();

        foreach (var i in idIntegrantes.Where(x => !yaDeportistas.Contains(x)))
        {
            Deportista deportista = new Deportista
            {
                IntegranteId = i,
                Categoria = Deportista.CategoriaDeportiva.Senior
            };

            _ = contexto.Add(deportista);
        }
        _ = contexto.SaveChanges();

        //Árbitros
        if (!contexto.ArbitroDB.Any())
        {
            foreach (var idIntegrante in idIntegrantes.OrderBy(_ => random.Next()).Take(idIntegrantes.Count / 3))
            {
                Arbitro arbitro = new Arbitro
                {
                    IntegranteId = idIntegrante,
                    AltaArbitro = DateTime.Now,
                    LicenciaFederativaNacional = "N_Licencia" + random.Next(1000, 9999).ToString(),
                    LicenciaFederativaInternacional = "I_Licencia" + random.Next(1000, 9999).ToString()
                };

                _ = contexto.ArbitroDB.Add(arbitro);
            }
        }
        _ = contexto.SaveChanges();

        //Competiciones
        if (!contexto.CompeticionDB.Any())
        {
            List<Guid> idModalidades = contexto.ModalidadDB.Select(x => x.Id).ToList();

            int numeroCompeticiones = random.Next(20, 70);

            for (int i = 0; i < numeroCompeticiones; i++)
            {
                Competicion competicion = new Competicion
                {
                    FechaCompeticion = DateTime.Now.AddDays(random.Next(5, 30)),
                    Tipo = Competicion.TipoCompeticiones.Preparatoria,
                    ModalidadId = idModalidades[random.Next(idModalidades.Count)]
                };

                _ = contexto.CompeticionDB.Add(competicion);
            }
            _ = contexto.SaveChanges();

            if (!contexto.TiradaDB.Any())
            {
                List<Guid> idCompeticiones = contexto.CompeticionDB.Select(x => x.Id).ToList();
                List<Guid> idDeportista = contexto.DeportistaDB.Select(x => x.Id).ToList();

                var combinaciones = idCompeticiones
                    .SelectMany(c => idDeportista.Select(d => (Competicion: c, Deportista: d)))
                    .OrderBy(_ => random.Next())
                    .Take(idIntegrantes.Count * 3)
                    .ToList();

                for (int i = 0; i < combinaciones.Count; i++)
                {
                    Tirada inscripcion = new Tirada
                    {
                        CompeticionId = combinaciones[i].Competicion,
                        DeportistaId = combinaciones[i].Deportista,
                        Admitido = true,
                        Puesto = i % 40 + 1,
                        Tanda = i / 40 + 1
                    };

                    _ = contexto.TiradaDB.Add(inscripcion);
                }
                _ = contexto.SaveChanges();
            }
        }

        Console.WriteLine("Datos insertados. Presione cualquier tecla para continuar...");
        Console.ReadKey();
    }
    catch (Exception ex)
    {
        Console.WriteLine(ex.GetBaseException().Message);
        Console.ReadKey();
    }
}

/// <summary>
/// Borra los datos de todas las tablas
/// </summary>
void TruncarValores()
{
    Console.WriteLine("¿Desea continuar (S/N)?");
    key = Console.ReadKey();

    if (key.KeyChar == 'S' || key.KeyChar == 's')
    {
        // Orden impuesto por las claves foráneas (TRUNCATE no las admite)
        using (var transaccion = contexto.Database.BeginTransaction())
        {
            contexto.TiradaDB.ExecuteDelete();
            contexto.CompeticionDB.ExecuteDelete();
            contexto.ArbitroDB.ExecuteDelete();
            contexto.DeportistaDB.ExecuteDelete();
            contexto.ModalidadDB.ExecuteDelete();
            contexto.IntegranteDB.ExecuteDelete();
            transaccion.Commit();
        }
        contexto.ChangeTracker.Clear();

        Console.WriteLine("Datos borrados");
    }
}

/// <summary
/// Ejemplo de lista
/// </summary>
void SeleccionarIntegrantes()
{
    List<Integrante> integrantes = contexto.IntegranteDB.ToList();

    foreach (Integrante integrante in integrantes)
    {
        Console.WriteLine("{0}, {1} - {2}", integrante.Apellidos, integrante.Nombre, integrante.PerfilUsuario);
    }

    Console.ReadKey();
}