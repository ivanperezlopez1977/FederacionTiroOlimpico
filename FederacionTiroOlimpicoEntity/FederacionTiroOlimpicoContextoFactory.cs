using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace FederacionTiroOlimpicoEntity;

// La usan dotnet-ef y la consola. Necesita permisos sobre el esquema, por eso lee
// appsettings.Admin.json (raíz de la solución), que no se versiona ni se empaqueta con la app.
public class FederacionTiroOlimpicoContextoFactory
    : IDesignTimeDbContextFactory<FederacionTiroOlimpicoContexto>
{
    private const string ProyectoMaui = "FederacionTiroOlimpicoMaui";

    public FederacionTiroOlimpicoContexto CreateDbContext(string[] args)
    {
        var raiz = BuscarRaiz(Directory.GetCurrentDirectory())
            ?? BuscarRaiz(AppContext.BaseDirectory)
            ?? throw new FileNotFoundException("No se encuentra appsettings.json del proyecto MAUI.");

        var configuracion = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(raiz, ProyectoMaui, "appsettings.json"), optional: false)
            .AddJsonFile(Path.Combine(raiz, "appsettings.Admin.json"), optional: true)
            .Build();

        var opciones = new DbContextOptionsBuilder<FederacionTiroOlimpicoContexto>();
        opciones.UsarMySql(configuracion);

        return new FederacionTiroOlimpicoContexto(opciones.Options);
    }

    private static string? BuscarRaiz(string inicio)
    {
        for (var d = new DirectoryInfo(inicio); d is not null; d = d.Parent)
        {
            if (File.Exists(Path.Combine(d.FullName, ProyectoMaui, "appsettings.json")))
                return d.FullName;
        }

        return null;
    }
}
