using FederacionTiroOlimpicoEntity;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoMaui.Services;

public class EstadisticasPersonalesService : IEstadisticasPersonalesService
{
    private readonly FederacionTiroOlimpicoContexto _context;

    // El DbContext no admite dos operaciones a la vez: se ejecutan de una en una.
    private readonly SemaphoreSlim _bloqueo = new(1, 1);

    public EstadisticasPersonalesService(FederacionTiroOlimpicoContexto context)
    {
        _context = context;
    }

    public async Task<EstadisticasPersonales?> ObtenerAsync(Guid integranteId)
    {
        await _bloqueo.WaitAsync();
        try
        {
            var deportistaId = await _context.DeportistaDB
                .AsNoTracking()
                .Where(d => d.IntegranteId == integranteId)
                .Select(d => (Guid?)d.Id)
                .FirstOrDefaultAsync();

            if (deportistaId is null) return null;

            var mias = await _context.TiradaDB
                .AsNoTracking()
                .Where(t => t.DeportistaId == deportistaId && t.Admitido)
                .Select(t => new
                {
                    t.CompeticionId,
                    t.Puntuacion,
                    t.Competicion!.FechaCompeticion,
                    t.Competicion.Tipo,
                    t.Competicion.ModalidadId,
                    Modalidad = t.Competicion.Modalidad!.Nombre,
                    t.Competicion.Modalidad.PuntuacionMaxima
                })
                .ToListAsync();

            var puntuadas = mias.Where(t => t.Puntuacion > 0).ToList();
            var modalidades = puntuadas.Select(t => t.ModalidadId).Distinct().ToList();

            // Media de la federación en las mismas modalidades, para comparar en la misma escala
            var federacion = await _context.TiradaDB
                .AsNoTracking()
                .Where(t => t.Admitido && t.Puntuacion > 0 && modalidades.Contains(t.Competicion!.ModalidadId))
                .GroupBy(t => t.Competicion!.ModalidadId)
                .Select(g => new { ModalidadId = g.Key, Media = g.Average(t => (double)t.Puntuacion), Tiradas = g.Count() })
                .ToDictionaryAsync(x => x.ModalidadId);

            var porModalidad = puntuadas
                .GroupBy(t => new { t.ModalidadId, t.Modalidad, t.PuntuacionMaxima })
                .Select(g =>
                {
                    federacion.TryGetValue(g.Key.ModalidadId, out var f);
                    return new EstadisticaModalidad(
                        g.Key.Modalidad,
                        g.Key.PuntuacionMaxima,
                        g.OrderBy(t => t.FechaCompeticion).Select(t => new TiradaPuntuada(t.FechaCompeticion, t.Tipo, t.Puntuacion)).ToList(),
                        f?.Media,
                        f?.Tiradas ?? 0);
                })
                .OrderByDescending(m => m.Tiradas.Count).ThenBy(m => m.Modalidad)
                .ToList();

            return new EstadisticasPersonales(
                mias.Select(t => t.CompeticionId).Distinct().Count(),
                puntuadas.Count,
                mias.Count - puntuadas.Count,
                porModalidad);
        }
        finally
        {
            _bloqueo.Release();
        }
    }
}
