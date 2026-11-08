using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoMaui.Services;

public class CompeticionesDeportistaService : ICompeticionesDeportistaService
{
    private readonly FederacionTiroOlimpicoContexto _context;

    public CompeticionesDeportistaService(FederacionTiroOlimpicoContexto context)
    {
        _context = context;
    }

    public Task<bool> EsDeportistaAsync(Guid integranteId)
        => _context.Set<Deportista>().AnyAsync(d => d.IntegranteId == integranteId);

    public async Task<IReadOnlyList<Tirada>> ObtenerTiradasAsync(Guid integranteId)
    {
        return await _context.Set<Tirada>()
            .AsNoTracking()
            .Where(t => t.Deportista!.IntegranteId == integranteId)
            .Include(t => t.Competicion)
                .ThenInclude(c => c!.Modalidad)
            .ToListAsync();
    }
}
