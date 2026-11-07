namespace FederacionTiroOlimpicoMaui.Services;

// Datos editables de una modalidad
public record DatosModalidad(
    string Nombre,
    string? Descripcion,
    string? Observaciones,
    string? TipoArma,
    int? NumeroSeries,
    int? DisparosSerie,
    int? PuntuacionMaxima,
    bool Olimpica);

// Una fila del listado
public record ModalidadResumen(
    Guid Id,
    string Nombre,
    string? TipoArma,
    int? NumeroSeries,
    int? DisparosSerie,
    int? PuntuacionMaxima,
    bool Olimpica,
    int Competiciones);

public record ResultadoModalidad(bool Correcto, string Mensaje);

public interface IGestionModalidadesService
{
    // Busca por nombre, tipo de arma o descripción (todas las palabras deben aparecer).
    Task<IReadOnlyList<ModalidadResumen>> BuscarAsync(string texto);

    Task<DatosModalidad?> ObtenerAsync(Guid id);

    Task<ResultadoModalidad> CrearAsync(DatosModalidad datos);

    Task<ResultadoModalidad> ActualizarAsync(Guid id, DatosModalidad datos);

    // No permite eliminar una modalidad que esté en uso en alguna competición.
    Task<ResultadoModalidad> EliminarAsync(Guid id);
}
