using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace FederacionTiroOlimpicoEntity;

public static class ConfiguracionBaseDatos
{
    private const string Seccion = "ConnectionStrings";

    public static string CadenaConexion(IConfiguration configuracion, string claveHost = "Host")
    {
        var constructor = new MySqlConnectionStringBuilder
        {
            Server = Valor(configuracion, claveHost),
            Port = uint.Parse(Valor(configuracion, "Port")),
            Database = Valor(configuracion, "Database"),
            UserID = Valor(configuracion, "User"),
            Password = configuracion[$"{Seccion}:Password"] ?? string.Empty
        };

        return constructor.ConnectionString;
    }

    // Versión fija: ServerVersion.AutoDetect abre una conexión cada vez que se llama.
    public static DbContextOptionsBuilder UsarMySql(
        this DbContextOptionsBuilder opciones, IConfiguration configuracion, string claveHost = "Host")
        => opciones.UseMySql(
            CadenaConexion(configuracion, claveHost),
            new MySqlServerVersion(Version.Parse(Valor(configuracion, "ServerVersion"))));

    private static string Valor(IConfiguration configuracion, string clave)
        => configuracion[$"{Seccion}:{clave}"] is { Length: > 0 } valor
            ? valor
            : throw new InvalidOperationException($"Falta {Seccion}:{clave} en la configuración.");
}
