using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.Services;

// Datos editables de una competición (el estado se cambia aparte)
public record DatosCompeticion(
    DateTime Fecha,
    Competicion.TipoCompeticiones Tipo,
    Guid ModalidadId,
    Guid? ArbitroId,
    string? Observaciones);

// Una fila del listado
public record CompeticionGestionResumen(
    Guid Id,
    DateTime Fecha,
    DateTime FechaLimite,
    Competicion.TipoCompeticiones Tipo,
    Competicion.EstadoCompeticiones Estado,
    string Modalidad,
    string? Arbitro,
    string? Observaciones,
    int Inscritos,      // tiradas admitidas
    int Pendientes);    // solicitudes sin admitir

public record OpcionModalidad(Guid Id, string Nombre);
public record OpcionArbitro(Guid Id, string Nombre);
public record OpcionesCompeticion(IReadOnlyList<OpcionModalidad> Modalidades, IReadOnlyList<OpcionArbitro> Arbitros);

// Deportista que todavía puede inscribirse en una competición
public record CandidatoInscripcion(Guid DeportistaId, string Nombre, Deportista.CategoriaDeportiva Categoria);

public record ResultadoCompeticion(bool Correcto, string Mensaje);

public interface IGestionCompeticionesService
{
    // Todas las competiciones, la más reciente primero (la búsqueda se hace en la pantalla).
    Task<IReadOnlyList<CompeticionGestionResumen>> ListarAsync();

    // Modalidades y árbitros en activo, para los selectores del formulario.
    Task<OpcionesCompeticion> ObtenerOpcionesAsync();

    Task<DatosCompeticion?> ObtenerAsync(Guid id);

    // La competición nace Abierta.
    Task<ResultadoCompeticion> CrearAsync(DatosCompeticion datos);

    Task<ResultadoCompeticion> ActualizarAsync(Guid id, DatosCompeticion datos);

    // Abierta ⇄ Cerrada y Cerrada → Finalizada (Finalizada es definitiva).
    Task<ResultadoCompeticion> CambiarEstadoAsync(Guid id, Competicion.EstadoCompeticiones nuevoEstado);

    // Solo si no tiene ninguna tirada ni solicitud.
    Task<ResultadoCompeticion> EliminarAsync(Guid id);

    // Deportistas activos que aún no están en la competición (y que no son su árbitro).
    Task<IReadOnlyList<CandidatoInscripcion>> ObtenerCandidatosAsync(Guid competicionId);

    // Inscribe a un deportista ya admitido, con tanda y puesto. Valida estado y fecha límite.
    Task<ResultadoCompeticion> InscribirAsync(Guid competicionId, Guid deportistaId, int tanda, int puesto);
}
