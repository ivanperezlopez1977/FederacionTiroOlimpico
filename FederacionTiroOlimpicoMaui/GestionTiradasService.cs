using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoMaui.Services;

public class GestionTiradasService : IGestionTiradasService
{
    // "Puesto dentro de la tanda (1 al 40 según galería)" — ver comentario de Tirada.Puesto
    private const int PuestoMaximo = 40;

    private readonly FederacionTiroOlimpicoContexto _context;

    public GestionTiradasService(FederacionTiroOlimpicoContexto context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<ResumenCompeticion>> ObtenerCompeticionesAsync()
    {
        _context.ChangeTracker.Clear();

        var competiciones = await _context.Set<Competicion>()
            .AsNoTracking()
            .Include(c => c.Modalidad)
            .Include(c => c.Arbitro)
                .ThenInclude(a => a!.Integrante)
            .ToListAsync();

        var pendientes = await _context.Set<Tirada>()
            .AsNoTracking()
            .Where(t => !t.Admitido)
            .GroupBy(t => t.CompeticionId)
            .Select(g => new { Id = g.Key, N = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.N);

        return competiciones
            .Select(c => new ResumenCompeticion(c, pendientes.GetValueOrDefault(c.Id)))
            .OrderByDescending(r => r.Pendientes > 0)
            .ThenByDescending(r => r.Competicion.FechaCompeticion)
            .ToList();
    }

    public async Task<IReadOnlyList<Tirada>> ObtenerTiradasAsync(Guid competicionId)
    {
        _context.ChangeTracker.Clear();

        return await _context.Set<Tirada>()
            .AsNoTracking()
            .Where(t => t.CompeticionId == competicionId)
            .Include(t => t.Deportista)
                .ThenInclude(d => d!.Integrante)
            .OrderBy(t => t.Admitido)      // false primero: las solicitudes pendientes arriba
            .ThenBy(t => t.Tanda)
            .ThenBy(t => t.Puesto)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Arbitro>> ObtenerArbitrosAsync()
    {
        _context.ChangeTracker.Clear();

        return await _context.Set<Arbitro>()
            .AsNoTracking()
            .Include(a => a.Integrante)
            .Where(a => a.Integrante!.FechaBaja == null)
            .OrderBy(a => a.Integrante!.Apellidos)
            .ThenBy(a => a.Integrante!.Nombre)
            .ToListAsync();
    }

    public async Task<ResultadoGestion> AsignarArbitroAsync(Guid competicionId, Guid? arbitroId)
    {
        _context.ChangeTracker.Clear();

        var competicion = await _context.Set<Competicion>()
            .Include(c => c.Arbitro)
            .FirstOrDefaultAsync(c => c.Id == competicionId);

        if (competicion is null)
            return new(false, "La competición ya no existe.");

        // Quitar el árbitro
        if (arbitroId is null)
        {
            competicion.Arbitro = null;
            await _context.SaveChangesAsync();
            return new(true, "Árbitro quitado de la competición.");
        }

        var arbitro = await _context.Set<Arbitro>()
            .Include(a => a.Integrante)
            .FirstOrDefaultAsync(a => a.Id == arbitroId);

        if (arbitro is null)
            return new(false, "El árbitro ya no existe.");

        if (arbitro.Integrante?.FechaBaja is not null)
            return new(false, "Ese árbitro está dado de baja en la federación.");

        // Un árbitro no puede arbitrar una competición en la que él mismo tira
        var participa = await _context.Set<Tirada>()
            .AnyAsync(t => t.CompeticionId == competicionId
                           && t.Deportista!.IntegranteId == arbitro.IntegranteId);

        if (participa)
            return new(false, "Ese árbitro participa como deportista en esta competición, así que no puede arbitrarla.");

        // Se asigna por la propiedad de navegación: no depende de cómo se llame la clave foránea
        competicion.Arbitro = arbitro;
        await _context.SaveChangesAsync();

        return new(true, "Árbitro guardado.");
    }

    public Task<int> ContarPendientesAsync()
        => _context.Set<Tirada>().AsNoTracking().CountAsync(t => !t.Admitido);

    public async Task<ResultadoGestion> GuardarAsync(Guid tiradaId, bool admitido, int tanda, int puesto, int puntuacion)
    {
        // Se limpia el seguimiento para no trabajar con valores antiguos de una carga anterior.
        _context.ChangeTracker.Clear();

        var tirada = await _context.Set<Tirada>()
            .Include(t => t.Competicion)
                .ThenInclude(c => c!.Modalidad)
            .FirstOrDefaultAsync(t => t.Id == tiradaId);

        if (tirada is null)
            return new(false, "La tirada ya no existe (puede que la hayan eliminado).");

        if (tanda < 0 || puesto < 0 || puntuacion < 0)
            return new(false, "Tanda, puesto y puntuación no pueden ser negativos.");

        var maxima = tirada.Competicion?.Modalidad?.PuntuacionMaxima;
        if (maxima is not null && puntuacion > maxima)
            return new(false, $"La puntuación máxima de esta modalidad es {maxima}.");

        if (admitido)
        {
            if (tanda < 1)
                return new(false, "Para admitir la tirada, indica una tanda (1 o mayor).");

            if (puesto < 1 || puesto > PuestoMaximo)
                return new(false, $"El puesto debe estar entre 1 y {PuestoMaximo}.");

            // Un puesto de una tanda solo puede tenerlo un deportista admitido
            var ocupadoPor = await _context.Set<Tirada>()
                .AsNoTracking()
                .Where(t => t.CompeticionId == tirada.CompeticionId
                            && t.Id != tirada.Id
                            && t.Admitido
                            && t.Tanda == tanda
                            && t.Puesto == puesto)
                .Select(t => t.Deportista!.Integrante!.Nombre + " " + t.Deportista!.Integrante!.Apellidos)
                .FirstOrDefaultAsync();

            if (ocupadoPor is not null)
                return new(false, $"El puesto {puesto} de la tanda {tanda} ya lo ocupa {ocupadoPor}.");
        }

        var eraSolicitud = !tirada.Admitido;

        tirada.Admitido = admitido;
        tirada.Tanda = tanda;
        tirada.Puesto = puesto;
        tirada.Puntuacion = puntuacion;
        await _context.SaveChangesAsync();

        return new(true, eraSolicitud && admitido
            ? $"Solicitud admitida: tanda {tanda}, puesto {puesto}."
            : "Cambios guardados.");
    }

    public async Task<ResultadoGestion> RechazarAsync(Guid tiradaId)
    {
        _context.ChangeTracker.Clear();

        var tirada = await _context.Set<Tirada>().FirstOrDefaultAsync(t => t.Id == tiradaId);
        if (tirada is null)
            return new(false, "La solicitud ya no existe.");

        if (tirada.Admitido)
            return new(false, "No se puede rechazar una tirada que ya está admitida.");

        _context.Set<Tirada>().Remove(tirada);
        await _context.SaveChangesAsync();
        return new(true, "Solicitud rechazada.");
    }
}
