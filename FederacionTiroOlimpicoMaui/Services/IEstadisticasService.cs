using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.Services;

public record ValorEstadistica(string Etiqueta, int Valor);

// Solo totales: no sale ningún dato personal.
public record EstadisticasDeportistas(
    int Deportistas,
    int ConInscripcion,
    int Inscripciones,
    IReadOnlyDictionary<Deportista.CategoriaDeportiva, int> PorCategoria,
    IReadOnlyList<int> PorNumeroDeCompeticiones,    // posición = nº de competiciones; la última agrupa el resto
    IReadOnlyList<ValorEstadistica> PorModalidad);  // de mayor a menor

public interface IEstadisticasService
{
    // Deportistas en activo e inscripciones admitidas (las solicitudes pendientes no cuentan).
    Task<EstadisticasDeportistas> ObtenerAsync();
}
