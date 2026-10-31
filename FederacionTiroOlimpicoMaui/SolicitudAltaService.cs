using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoMaui.Services;

public class SolicitudAltaService : ISolicitudAltaService
{
    private readonly FederacionTiroOlimpicoContexto _context;

    public SolicitudAltaService(FederacionTiroOlimpicoContexto context)
    {
        _context = context;
    }

    private Task<Guid?> ObtenerDeportistaIdAsync(Guid integranteId)
        => _context.Set<Deportista>()
            .AsNoTracking()
            .Where(d => d.IntegranteId == integranteId)
            .Select(d => (Guid?)d.Id)
            .FirstOrDefaultAsync();

    public async Task<IReadOnlyList<Competicion>?> ObtenerDisponiblesAsync(Guid integranteId)
    {
        var deportistaId = await ObtenerDeportistaIdAsync(integranteId);
        if (deportistaId is null) return null;

        // Competiciones donde ya tiene alguna tirada (solicitada o con puntuación)
        var yaInscritas = _context.Set<Tirada>()
            .Where(t => t.DeportistaId == deportistaId)
            .Select(t => t.CompeticionId);

        return await _context.Set<Competicion>()
            .AsNoTracking()
            .Include(c => c.Modalidad)
            .Where(c => c.Estado == Competicion.EstadoCompeticiones.Abierta
                        && !yaInscritas.Contains(c.Id))
            .OrderBy(c => c.FechaCompeticion)
            .ToListAsync();
    }

    public async Task<ResultadoSolicitud> SolicitarAsync(Guid integranteId, Guid competicionId)
    {
        // Se vuelve a validar todo aquí: desde que se cargó la lista la competición
        // pudo cerrarse o la solicitud pudo hacerse desde otro dispositivo.
        var deportistaId = await ObtenerDeportistaIdAsync(integranteId);
        if (deportistaId is null)
            return new(false, "Tu usuario no tiene ficha de deportista.");

        var competicion = await _context.Set<Competicion>()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == competicionId);

        if (competicion is null)
            return new(false, "La competición ya no existe.");

        if (competicion.Estado != Competicion.EstadoCompeticiones.Abierta)
            return new(false, "La competición ya no está abierta.");

        var yaExiste = await _context.Set<Tirada>()
            .AnyAsync(t => t.DeportistaId == deportistaId && t.CompeticionId == competicionId);

        if (yaExiste)
            return new(false, "Ya tienes una solicitud o una tirada en esta competición.");

        // Admitido = false: es una solicitud. Un coordinador la admitirá y le asignará tanda y puesto.
        // Tanda/Puesto/Puntuacion quedan a 0 mientras tanto (son int no anulables).
        _context.Set<Tirada>().Add(new Tirada
        {
            DeportistaId = deportistaId.Value,
            CompeticionId = competicionId,
            Admitido = false,
            Tanda = 0,
            Puesto = 0,
            Puntuacion = 0
        });

        await _context.SaveChangesAsync();
        return new(true, "Solicitud enviada. Un coordinador te asignará tanda y puesto.");
    }
}
