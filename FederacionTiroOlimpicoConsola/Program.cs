// Administración de la base de datos: crea/actualiza el esquema y carga los datos de prueba.
// Usa la cuenta de administrador de appsettings.Admin.json (ver README); la app MAUI no migra.

using FederacionTiroOlimpicoEntity;
using Microsoft.EntityFrameworkCore;

var interactiva = !Console.IsInputRedirected && !Console.IsOutputRedirected;

while (true)
{
    if (interactiva)
        Console.Clear();

    Console.WriteLine("=== Federación de Tiro Olímpico · Administración de la base de datos ===");
    Console.WriteLine();
    MostrarEstado();
    Console.WriteLine();
    Console.WriteLine("  1. Crear o actualizar la base de datos (aplica las migraciones pendientes)");
    Console.WriteLine("  2. Cargar datos de prueba (solo si la base de datos está vacía)");
    Console.WriteLine("  3. Empezar de cero: borrar la base de datos, crearla y cargar datos de prueba");
    Console.WriteLine("  0. Salir");
    Console.WriteLine();
    Console.Write("Opción: ");

    var opcion = Console.ReadLine()?.Trim();
    if (opcion is null or "0")
        break;

    Console.WriteLine();
    try
    {
        switch (opcion)
        {
            case "1": CrearOActualizar(); break;
            case "2": CargarDatosDePrueba(); break;
            case "3": EmpezarDeCero(); break;
            default: Console.WriteLine("Opción no válida."); break;
        }
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Error: {ex.GetBaseException().Message}");
        Console.ResetColor();
    }

    Pausa();
}

static FederacionTiroOlimpicoContexto NuevoContexto()
    => new FederacionTiroOlimpicoContextoFactory().CreateDbContext([]);

static void MostrarEstado()
{
    try
    {
        using var contexto = NuevoContexto();
        var conexion = contexto.Database.GetDbConnection();
        Console.WriteLine($"Servidor:      {conexion.DataSource}  ·  Base de datos: {conexion.Database}");

        if (contexto.Database.HasPendingModelChanges())
            Escribir(ConsoleColor.Yellow,
                "Aviso:         el modelo tiene cambios sin migración. Crea una con 'dotnet ef migrations add' (ver README).");

        if (!contexto.Database.CanConnect())
        {
            Escribir(ConsoleColor.Yellow, "Estado:        la base de datos no existe todavía → opción 1 o 3.");
            return;
        }

        var pendientes = contexto.Database.GetPendingMigrations().ToList();
        if (pendientes.Count > 0)
        {
            Escribir(ConsoleColor.Yellow, $"Estado:        {pendientes.Count} migración(es) pendiente(s) → opción 1.");
            return;
        }

        Escribir(ConsoleColor.Green, "Estado:        esquema al día.");
        Console.WriteLine(
            $"Datos:         {contexto.IntegranteDB.Count()} integrantes · {contexto.DeportistaDB.Count()} deportistas · " +
            $"{contexto.ArbitroDB.Count()} árbitros · {contexto.ModalidadDB.Count()} modalidades · " +
            $"{contexto.CompeticionDB.Count()} competiciones · {contexto.TiradaDB.Count()} tiradas");
    }
    catch (Exception ex)
    {
        Escribir(ConsoleColor.Red, $"No se puede conectar: {ex.GetBaseException().Message}");
        Console.WriteLine("Comprueba que MySQL está arrancado y las credenciales de appsettings.Admin.json.");
    }
}

static void CrearOActualizar()
{
    using var contexto = NuevoContexto();
    var pendientes = contexto.Database.CanConnect()
        ? contexto.Database.GetPendingMigrations().ToList()
        : contexto.Database.GetMigrations().ToList();

    if (pendientes.Count == 0)
    {
        Console.WriteLine("La base de datos ya está al día. No hay nada que aplicar.");
        return;
    }

    foreach (var migracion in pendientes)
        Console.WriteLine($"  · {migracion}");

    contexto.Database.Migrate();
    Escribir(ConsoleColor.Green, $"Aplicadas {pendientes.Count} migración(es).");
}

static void CargarDatosDePrueba()
{
    using var contexto = NuevoContexto();
    if (!contexto.Database.CanConnect() || contexto.Database.GetPendingMigrations().Any())
    {
        Console.WriteLine("Primero crea o actualiza la base de datos (opción 1).");
        return;
    }

    if (contexto.IntegranteDB.Any())
    {
        Console.WriteLine("La base de datos ya tiene datos; no se carga nada para no duplicarlos.");
        Console.WriteLine("Si quieres volver a los datos de prueba, usa la opción 3.");
        return;
    }

    DbSeeder.Seed(contexto);
    Escribir(ConsoleColor.Green, "Datos de prueba cargados.");
    Console.WriteLine("Usuarios: usuario-Director-0, usuario-Coordinador-0, usuario-Deportista-0..2 · contraseña: 1234");
}

static void EmpezarDeCero()
{
    using (var contexto = NuevoContexto())
    {
        var nombre = contexto.Database.GetDbConnection().Database;
        Escribir(ConsoleColor.Yellow, $"Se borrará la base de datos '{nombre}' con TODOS sus datos.");
        Console.Write("Escribe BORRAR para confirmar: ");
        if (Console.ReadLine()?.Trim() != "BORRAR")
        {
            Console.WriteLine("Cancelado. No se ha borrado nada.");
            return;
        }

        contexto.Database.EnsureDeleted();
        Console.WriteLine("Base de datos borrada.");
    }

    CrearOActualizar();
    CargarDatosDePrueba();
}

static void Escribir(ConsoleColor color, string texto)
{
    Console.ForegroundColor = color;
    Console.WriteLine(texto);
    Console.ResetColor();
}

static void Pausa()
{
    Console.WriteLine();
    Console.Write("Pulsa Intro para volver al menú...");
    if (Console.ReadLine() is null)
        Environment.Exit(0);
}
