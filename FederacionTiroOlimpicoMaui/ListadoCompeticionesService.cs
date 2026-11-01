using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoMaui.Services;

public class ListadoCompeticionesService : IListadoCompeticionesService
{
    private readonly FederacionTiroOlimpicoContexto _context;

    public ListadoCompeticionesService(FederacionTiroOlimpicoContexto context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<CompeticionResumen>> ObtenerAsync()
    {
        var competiciones = await _context.Set<Competicion>()
            .AsNoTracking()
            .Include(c => c.Modalidad)
            .Include(c => c.Arbitro)
                .ThenInclude(a => a!.Integrante)
            .OrderByDescending(c => c.FechaCompeticion)
            .ToListAsync();

        // Deportistas distintos con alguna tirada admitida en cada competición
        var participantes = await _context.Set<Tirada>()
            .AsNoTracking()
            .Where(t => t.Admitido)
            .GroupBy(t => t.CompeticionId)
            .Select(g => new { Id = g.Key, N = g.Select(t => t.DeportistaId).Distinct().Count() })
            .ToDictionaryAsync(x => x.Id, x => x.N);

        return competiciones
            .Select(c => new CompeticionResumen(c, participantes.GetValueOrDefault(c.Id)))
            .ToList();
    }
}
