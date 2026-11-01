using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.Services;

public interface ICompeticionesDeportistaService
{
    // ¿Este integrante tiene ficha de deportista?
    Task<bool> EsDeportistaAsync(Guid integranteId);

    // Todas las tiradas del deportista, con su competición y su modalidad cargadas.
    Task<IReadOnlyList<Tirada>> ObtenerTiradasAsync(Guid integranteId);
}
