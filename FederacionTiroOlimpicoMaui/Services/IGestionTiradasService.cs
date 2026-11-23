using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.Services;

public record ResumenCompeticion(Competicion Competicion, int Pendientes);
public record ResultadoGestion(bool Correcto, string Mensaje);

public interface IGestionTiradasService
{
    // Todas las competiciones; primero las que tienen solicitudes pendientes.
    Task<IReadOnlyList<ResumenCompeticion>> ObtenerCompeticionesAsync();

    // Tiradas de una competición con el deportista y su integrante cargados (pendientes primero).
    Task<IReadOnlyList<Tirada>> ObtenerTiradasAsync(Guid competicionId);

    // Árbitros en activo (su integrante no está dado de baja), ordenados por apellidos.
    Task<IReadOnlyList<Arbitro>> ObtenerArbitrosAsync();

    // Asigna (o quita, con null) el árbitro responsable de una competición.
    Task<ResultadoGestion> AsignarArbitroAsync(Guid competicionId, Guid? arbitroId);

    // Nº total de solicitudes sin admitir.
    Task<int> ContarPendientesAsync();

    // Admite / modifica una tirada. Valida rangos y que el puesto no esté ocupado.
    Task<ResultadoGestion> GuardarAsync(Guid tiradaId, bool admitido, int tanda, int puesto, int puntuacion);

    // Elimina una solicitud que todavía no está admitida.
    Task<ResultadoGestion> RechazarAsync(Guid tiradaId);

    // Sortea tandas y puestos de los admitidos (y, si se pide, admite también las solicitudes pendientes).
    // Reparte a los tiradores en el menor número de tandas posible, equilibradas, sin pasar de puestosPorTanda.
    Task<ResultadoGestion> DistribuirAsync(Guid competicionId, int puestosPorTanda, bool incluirPendientes);
}
