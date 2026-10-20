using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace FederacionTiroOlimpicoEntity;

public class FederacionTiroOlimpicoContextoFactory
    : IDesignTimeDbContextFactory<FederacionTiroOlimpicoContexto>
{
    public FederacionTiroOlimpicoContexto CreateDbContext(string[] args)
    {
        var directorio = new DirectoryInfo(Directory.GetCurrentDirectory());
        string? ruta = null;

        while (directorio != null)
        {
            var candidata = Path.Combine(
                directorio.FullName,
                "FederacionTiroOlimpicoMaui",
                "appsettings.json");

            if (File.Exists(candidata))
            {
                ruta = candidata;
                break;
            }

            candidata = Path.Combine(
                directorio.FullName,
                "appsettings.json");

            if (File.Exists(candidata))
            {
                ruta = candidata;
                break;
            }

            directorio = directorio.Parent;
        }

        if (ruta == null)
            throw new FileNotFoundException(
                "No se encuentra appsettings.json del proyecto MAUI.");

        var configuration = new ConfigurationBuilder()
            .AddJsonFile(ruta, optional: false)
            .Build();

        var host = configuration["Host"];
        var port = configuration["ConnectionStrings:Port"];
        var database = configuration["ConnectionStrings:Database"];
        var user = configuration["ConnectionStrings:User"];
        var password = configuration["ConnectionStrings:Password"];

        var connectionString =
            $"Server={host};Port={port};Database={database};" +
            $"User={user};Password={password};";

        var options = new DbContextOptionsBuilder<FederacionTiroOlimpicoContexto>()
            .UseMySql(
                connectionString,
                ServerVersion.AutoDetect(connectionString))
            .Options;

        return new FederacionTiroOlimpicoContexto(options);
    }
}