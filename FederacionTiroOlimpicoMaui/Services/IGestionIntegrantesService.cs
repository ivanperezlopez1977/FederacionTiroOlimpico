using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.Services;

// Datos editables de un integrante (la contraseña va aparte)
public record DatosIntegrante(
    string Nombre,
    string Apellidos,
    string Usuario,
    Integrante.Perfil Perfil,
    DateTime FechaNacimiento,
    string? Direccion,
    string? Telefono,
    string? Email,
    Deportista.CategoriaDeportiva Categoria,
    byte[]? Foto = null);

// Una fila del listado
public record IntegranteResumen(
    Guid Id,
    string Nombre,
    string Apellidos,
    string Usuario,
    Integrante.Perfil Perfil,
    Deportista.CategoriaDeportiva? Categoria,
    DateTime? FechaBaja,
    byte[]? Foto);

public record ResultadoIntegrante(bool Correcto, string Mensaje);

public interface IGestionIntegrantesService
{
    // Busca por nombre, apellidos, usuario o correo (todas las palabras deben aparecer).
    Task<IReadOnlyList<IntegranteResumen>> BuscarAsync(string texto, bool incluirBajas);

    Task<DatosIntegrante?> ObtenerAsync(Guid id);

    // Crea el integrante y, en la misma transacción, su ficha de deportista.
    Task<ResultadoIntegrante> CrearAsync(DatosIntegrante datos, string password);

    // nuevaPassword vacía = no se toca la contraseña.
    Task<ResultadoIntegrante> ActualizarAsync(Guid id, DatosIntegrante datos, string? nuevaPassword, Guid idActual);

    // Sin competiciones → se borra de la base de datos. Con competiciones → se pone FechaBaja.
    Task<ResultadoIntegrante> DarDeBajaAsync(Guid id, Guid idActual);

    // Quita la FechaBaja (solo aplica a las bajas lógicas).
    Task<ResultadoIntegrante> ReactivarAsync(Guid id);
}
