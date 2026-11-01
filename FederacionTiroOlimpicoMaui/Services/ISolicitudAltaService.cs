using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.Services;

public record ResultadoSolicitud(bool Correcto, string Mensaje);

public interface ISolicitudAltaService
{
    // Competiciones abiertas en las que el deportista todavía no tiene ninguna tirada.
    // Devuelve null si el integrante no tiene ficha de deportista.
    Task<IReadOnlyList<Competicion>?> ObtenerDisponiblesAsync(Guid integranteId);

    // Crea la tirada "pendiente" (Tanda 0, Puesto 0) que representa la solicitud.
    Task<ResultadoSolicitud> SolicitarAsync(Guid integranteId, Guid competicionId);
}
