// See https://aka.ms/new-console-template for more information

using FederacionTiroOlimpicoConsultasLectura;
using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;

ConsoleKeyInfo key;

FederacionTiroOlimpicoContexto contexto = new FederacionTiroOlimpicoContexto();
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

        JObject json = JObject.Parse(File.ReadAllText(".\\ValoresTablas\\DatosDePrueba.json"));

        var integrantes = json["integrantes"].ToList();

        Console.WriteLine("Añadiendo integrantes");

        foreach (var i in integrantes)
        {
            Integrante integrante = i.ToObject<Integrante>();
            integrante.FechaAlta = DateTime.Now;

            if (!contexto.IntegranteDB.Any(x => x.Nombre == integrante.Nombre && x.Apellidos == integrante.Apellidos))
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
        foreach (var i in idIntegrantes)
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
            for (int i = 0; i < idIntegrantes.Count / 3; i++)
            {
                Arbitro arbitro = new Arbitro
                {
                    IntegranteId = idIntegrantes[random.Next(0, idIntegrantes.Count - 1)],
                    AltaArbitro = DateTime.Now,
                    Internacional = Convert.ToBoolean(random.Next(0, 1))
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
                    Fecha = DateTime.Now.AddDays(random.Next(5, 30)),
                    Tipo = Competicion.TipoCompeticiones.Preparatoria,
                    ModalidadId = idModalidades[random.Next(0, idModalidades.Count - 1)]
                };

                _ = contexto.CompeticionDB.Add(competicion);
            }
            _ = contexto.SaveChanges();

            if (!contexto.InscripcionDB.Any())
            {
                List<Guid> idCompeticiones = contexto.CompeticionDB.Select(x => x.Id).ToList();
                List<Guid> idDeportista = contexto.DeportistaDB.Select(x => x.Id).ToList();

                for (int i = 0; i < idIntegrantes.Count * 3; i++)
                {
                    Inscripcion inscripcion = new Inscripcion
                    {
                        CompeticionId = idCompeticiones[random.Next(idCompeticiones.Count - 1)],
                        DeportistaId = idDeportista[random.Next(idDeportista.Count - 1)],
                        Fecha = DateTime.Now,
                        Puesto = random.Next(20),
                        Tanda = random.Next(3)
                    };

                    _ = contexto.InscripcionDB.Add(inscripcion);
                }
                _ = contexto.SaveChanges();

                //if(!contexto.Arbitraje.Any())
                //{
                //    List<int> idArbitro = contexto.Arbitro.Select(x => x.Id).ToList();

                //    for (int i = 0; i < idCompeticiones.Count; i++)
                //    {
                //        Arbitraje  arbitraje = new Arbitraje
                //        {
                //            CompeticionId=idCompeticiones[i],

                //        }
                //    }
                //}
            }
        }

        Console.WriteLine("Datos insertados. Presione cualquier tecla para continuar...");
        Console.ReadKey();
    }
    catch(Exception ex)
    { 
        Console.WriteLine(ex.Message); 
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
        contexto.Database.ExecuteSqlRaw("truncate table arbitros");
        contexto.Database.ExecuteSqlRaw("truncate table modalidades");
        contexto.Database.ExecuteSqlRaw("truncate table integrantes");

        Console.WriteLine("Datos borrados");
    }
}

/// <summary
/// Ejemplo de lista
/// </summary>
void SeleccionarIntegrantes()
{
    IntegrantesLectura lista = new IntegrantesLectura();

    List<Integrante> integrantes = lista.listaIntegrantes().ToList();

    foreach (Integrante integrante in integrantes)
    {
        Console.WriteLine(integrante.Nombre);
    }

    Console.ReadKey();
}