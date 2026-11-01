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

    // Set<T>() en vez de un DbSet concreto: así no depende del nombre que le hayas
    // dado en tu contexto (TiradaDB, TiradasDB...). Funciona mientras la entidad esté mapeada.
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
