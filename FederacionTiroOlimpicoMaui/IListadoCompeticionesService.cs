using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.Services;

// Una competición con el nº de deportistas admitidos en ella
public record CompeticionResumen(Competicion Competicion, int Participantes);

public interface IListadoCompeticionesService
{
    // Todas las competiciones, de la más reciente a la más antigua, con modalidad y árbitro cargados.
    Task<IReadOnlyList<CompeticionResumen>> ObtenerAsync();
}
