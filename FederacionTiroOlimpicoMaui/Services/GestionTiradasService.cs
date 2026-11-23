using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoMaui.Services;

public class GestionTiradasService : IGestionTiradasService
{
    private const int PuestoMaximo = 40;

    // Tope para las modalidades que no definen su puntuación máxima
    public const int PuntuacionMaximaPorDefecto = 1200;

    private const string CompeticionFinalizada = "La competición está finalizada y no se puede modificar.";

    // El DbContext no admite dos operaciones a la vez: se ejecutan de una en una.
    private readonly SemaphoreSlim _bloqueo = new(1, 1);

    private readonly FederacionTiroOlimpicoContexto _context;

    public GestionTiradasService(FederacionTiroOlimpicoContexto context)
    {
        _context = context;
    }

    public Task<IReadOnlyList<ResumenCompeticion>> ObtenerCompeticionesAsync()
        => EnExclusivaAsync(() => ObtenerCompeticionesInternoAsync());

    public Task<IReadOnlyList<Tirada>> ObtenerTiradasAsync(Guid competicionId)
        => EnExclusivaAsync(() => ObtenerTiradasInternoAsync(competicionId));

    public Task<IReadOnlyList<Arbitro>> ObtenerArbitrosAsync()
        => EnExclusivaAsync(() => ObtenerArbitrosInternoAsync());

    public Task<ResultadoGestion> AsignarArbitroAsync(Guid competicionId, Guid? arbitroId)
        => EnExclusivaAsync(() => Transaccion.EjecutarAsync(_context, () => AsignarArbitroInternoAsync(competicionId, arbitroId)));

    public Task<ResultadoGestion> GuardarAsync(Guid tiradaId, bool admitido, int tanda, int puesto, int puntuacion)
        => EnExclusivaAsync(() => Transaccion.EjecutarAsync(_context, () => GuardarInternoAsync(tiradaId, admitido, tanda, puesto, puntuacion)));

    public Task<ResultadoGestion> RechazarAsync(Guid tiradaId)
        => EnExclusivaAsync(() => Transaccion.EjecutarAsync(_context, () => RechazarInternoAsync(tiradaId)));

    public Task<ResultadoGestion> DistribuirAsync(Guid competicionId, int puestosPorTanda, bool incluirPendientes)
        => EnExclusivaAsync(() => Transaccion.EjecutarAsync(_context, () => DistribuirInternoAsync(competicionId, puestosPorTanda, incluirPendientes)));

    public Task<int> ContarPendientesAsync()
        => EnExclusivaAsync(ContarPendientesInternoAsync);

    private async Task<T> EnExclusivaAsync<T>(Func<Task<T>> operacion)
    {
        await _bloqueo.WaitAsync();
        try
        {
            return await operacion();
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    private async Task<IReadOnlyList<ResumenCompeticion>> ObtenerCompeticionesInternoAsync()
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

    private async Task<IReadOnlyList<Tirada>> ObtenerTiradasInternoAsync(Guid competicionId)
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

    private async Task<IReadOnlyList<Arbitro>> ObtenerArbitrosInternoAsync()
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

    private async Task<ResultadoGestion> AsignarArbitroInternoAsync(Guid competicionId, Guid? arbitroId)
    {
        _context.ChangeTracker.Clear();

        var competicion = await _context.Set<Competicion>()
            .Include(c => c.Arbitro)
            .FirstOrDefaultAsync(c => c.Id == competicionId);

        if (competicion is null)
            return new(false, "La competición ya no existe.");

        if (competicion.Estado == Competicion.EstadoCompeticiones.Finalizada)
            return new(false, CompeticionFinalizada);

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

    private Task<int> ContarPendientesInternoAsync()
        => _context.Set<Tirada>().AsNoTracking().CountAsync(t => !t.Admitido);

    private async Task<ResultadoGestion> GuardarInternoAsync(Guid tiradaId, bool admitido, int tanda, int puesto, int puntuacion)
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

        if (tirada.Competicion?.Estado == Competicion.EstadoCompeticiones.Finalizada)
            return new(false, CompeticionFinalizada);

        var maxima = tirada.Competicion?.Modalidad?.PuntuacionMaxima ?? PuntuacionMaximaPorDefecto;
        if (puntuacion > maxima)
            return new(false, $"La puntuación máxima de esta modalidad es {maxima}.");

        if (!admitido)
        {
            // Desde el día de la competición un 0 también es un resultado
            if (tirada.Admitido && (tirada.Puntuacion > 0 || tirada.Competicion?.FechaCompeticion.Date <= DateTime.Today))
                return new(false, "No se puede quitar la admisión a una tirada con resultado o de una competición ya celebrada.");

            if (puntuacion > 0)
                return new(false, "Para registrar una puntuación, la tirada debe estar admitida.");
        }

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

    private async Task<ResultadoGestion> RechazarInternoAsync(Guid tiradaId)
    {
        _context.ChangeTracker.Clear();

        var tirada = await _context.Set<Tirada>()
            .Include(t => t.Competicion)
            .FirstOrDefaultAsync(t => t.Id == tiradaId);
        if (tirada is null)
            return new(false, "La solicitud ya no existe.");

        if (tirada.Admitido)
            return new(false, "No se puede rechazar una tirada que ya está admitida.");

        if (tirada.Competicion?.Estado == Competicion.EstadoCompeticiones.Finalizada)
            return new(false, CompeticionFinalizada);

        if (tirada.Puntuacion > 0)
            return new(false, "No se puede rechazar una tirada que tiene puntuación.");

        _context.Set<Tirada>().Remove(tirada);
        await _context.SaveChangesAsync();
        return new(true, "Solicitud rechazada.");
    }

    private async Task<ResultadoGestion> DistribuirInternoAsync(Guid competicionId, int puestosPorTanda, bool incluirPendientes)
    {
        _context.ChangeTracker.Clear();

        if (puestosPorTanda < 1 || puestosPorTanda > PuestoMaximo)
            return new(false, $"Los puestos por tanda deben estar entre 1 y {PuestoMaximo}.");

        var competicion = await _context.Set<Competicion>()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == competicionId);

        if (competicion is null)
            return new(false, "La competición ya no existe.");

        if (competicion.Estado == Competicion.EstadoCompeticiones.Finalizada)
            return new(false, CompeticionFinalizada);

        var tiradas = await _context.Set<Tirada>()
            .Where(t => t.CompeticionId == competicionId && (t.Admitido || incluirPendientes))
            .ToListAsync();

        if (tiradas.Count == 0)
            return new(false, incluirPendientes
                ? "No hay deportistas inscritos ni solicitudes que distribuir."
                : "No hay deportistas admitidos que distribuir.");

        // Recolocar a quien ya tiene resultado descuadraría la hoja de resultados
        if (tiradas.Any(t => t.Puntuacion > 0))
            return new(false, "Ya hay puntuaciones registradas: la distribución automática solo se hace antes de tirar.");

        // Sorteo: orden aleatorio
        var sorteo = tiradas.OrderBy(_ => Random.Shared.Next()).ToList();

        // El menor número de tandas posible; se reparten por turnos para que queden
        // equilibradas (10 tiradores en tandas de 4 → 4, 3 y 3) y con los puestos seguidos
        var numeroTandas = (sorteo.Count + puestosPorTanda - 1) / puestosPorTanda;
        var porTanda = (sorteo.Count + numeroTandas - 1) / numeroTandas;

        for (var i = 0; i < sorteo.Count; i++)
        {
            sorteo[i].Admitido = true;
            sorteo[i].Tanda = i % numeroTandas + 1;
            sorteo[i].Puesto = i / numeroTandas + 1;
        }

        await _context.SaveChangesAsync();

        return new(true, numeroTandas == 1
            ? $"{sorteo.Count} deportista(s) distribuido(s) en 1 tanda."
            : $"{sorteo.Count} deportistas distribuidos en {numeroTandas} tandas de hasta {porTanda} puestos.");
    }
}
