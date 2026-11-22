using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.Services;

public record TiradaPuntuada(DateTime Fecha, Competicion.TipoCompeticiones Tipo, int Puntuacion);

public record EstadisticaModalidad(
    string Modalidad,
    int? PuntuacionMaxima,
    IReadOnlyList<TiradaPuntuada> Tiradas,      // de la más antigua a la más reciente
    double? MediaFederacion,                    // todas las tiradas puntuadas de la modalidad
    int TiradasFederacion);

public record EstadisticasPersonales(
    int Competiciones,
    int TiradasPuntuadas,
    int PendientesDePuntuar,
    IReadOnlyList<EstadisticaModalidad> PorModalidad);

public interface IEstadisticasPersonalesService
{
    // Tiradas admitidas del integrante. Cuenta como puntuada la que tiene más de 0 puntos.
    // Devuelve null si no tiene ficha de deportista.
    Task<EstadisticasPersonales?> ObtenerAsync(Guid integranteId);
}
