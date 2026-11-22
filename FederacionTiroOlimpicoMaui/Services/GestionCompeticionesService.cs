using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoMaui.Services;

public class GestionCompeticionesService : IGestionCompeticionesService
{
    private const int PuestoMaximo = 40;

    private readonly FederacionTiroOlimpicoContexto _context;

    // El DbContext no admite dos operaciones a la vez: se ejecutan de una en una.
    private readonly SemaphoreSlim _bloqueo = new(1, 1);

    public GestionCompeticionesService(FederacionTiroOlimpicoContexto context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<CompeticionGestionResumen>> ListarAsync()
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var competiciones = await _context.Set<Competicion>()
                .AsNoTracking()
                .Include(c => c.Modalidad)
                .Include(c => c.Arbitro)
                    .ThenInclude(a => a!.Integrante)
                .OrderByDescending(c => c.FechaCompeticion)
                .ToListAsync();

            var conteos = await _context.Set<Tirada>()
                .AsNoTracking()
                .GroupBy(t => t.CompeticionId)
                .Select(g => new { Id = g.Key, Total = g.Count(), Pendientes = g.Count(t => !t.Admitido) })
                .ToDictionaryAsync(x => x.Id);

            return competiciones.Select(c =>
            {
                conteos.TryGetValue(c.Id, out var n);
                var total = n?.Total ?? 0;
                var pendientes = n?.Pendientes ?? 0;

                return new CompeticionGestionResumen(
                    c.Id, c.FechaCompeticion, c.FechaLimite, c.Tipo, c.Estado,
                    c.Modalidad?.Nombre ?? "(sin modalidad)",
                    c.Arbitro?.Integrante is { } i ? $"{i.Nombre} {i.Apellidos}" : null,
                    c.Observaciones, total - pendientes, pendientes);
            }).ToList();
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<OpcionesCompeticion> ObtenerOpcionesAsync()
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var modalidades = await _context.Set<Modalidad>()
                .AsNoTracking()
                .OrderBy(m => m.Nombre)
                .Select(m => new OpcionModalidad(m.Id, m.Nombre))
                .ToListAsync();

            var arbitros = await _context.Set<Arbitro>()
                .AsNoTracking()
                .Where(a => a.Integrante!.FechaBaja == null)
                .OrderBy(a => a.Integrante!.Apellidos).ThenBy(a => a.Integrante!.Nombre)
                .Select(a => new OpcionArbitro(a.Id, a.Integrante!.Apellidos + ", " + a.Integrante!.Nombre))
                .ToListAsync();

            return new OpcionesCompeticion(modalidades, arbitros);
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<DatosCompeticion?> ObtenerAsync(Guid id)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var c = await _context.Set<Competicion>()
                .AsNoTracking()
                .Include(x => x.Arbitro)
                .FirstOrDefaultAsync(x => x.Id == id);

            return c is null
                ? null
                : new DatosCompeticion(c.FechaCompeticion, c.Tipo, c.ModalidadId, c.Arbitro?.Id, c.Observaciones);
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoCompeticion> CrearAsync(DatosCompeticion datos)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            if (datos.Fecha.Date < DateTime.Today)
                return new(false, "La fecha de la competición no puede ser anterior a hoy.");

            if (!await _context.Set<Modalidad>().AnyAsync(m => m.Id == datos.ModalidadId))
                return new(false, "La modalidad elegida ya no existe.");

            var competicion = new Competicion
            {
                FechaCompeticion = datos.Fecha.Date,
                Tipo = datos.Tipo,
                ModalidadId = datos.ModalidadId,
                Estado = Competicion.EstadoCompeticiones.Abierta,
                Observaciones = datos.Observaciones
            };

            if (datos.ArbitroId is { } arbitroId)
            {
                var error = await ValidarArbitroAsync(arbitroId, competicionId: null);
                if (error is not null) return new(false, error);

                // Se asigna por la propiedad de navegación (no hay propiedad de clave foránea)
                competicion.Arbitro = await _context.Set<Arbitro>().FirstAsync(a => a.Id == arbitroId);
            }

            _context.Set<Competicion>().Add(competicion);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
                return new(false, "No se ha podido guardar la competición. Revisa que las observaciones no sean demasiado largas.");
            }

            return new(true, $"Competición del {datos.Fecha:dd/MM/yyyy} creada y abierta a inscripciones.");
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoCompeticion> ActualizarAsync(Guid id, DatosCompeticion datos)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var c = await _context.Set<Competicion>()
                .Include(x => x.Arbitro)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (c is null)
                return new(false, "La competición ya no existe. Actualiza el listado.");

            if (c.Estado == Competicion.EstadoCompeticiones.Finalizada)
                return new(false, "Una competición finalizada no se puede modificar.");

            if (datos.Fecha.Date != c.FechaCompeticion.Date && datos.Fecha.Date < DateTime.Today)
                return new(false, "La nueva fecha no puede ser anterior a hoy.");

            if (datos.ModalidadId != c.ModalidadId)
            {
                if (!await _context.Set<Modalidad>().AnyAsync(m => m.Id == datos.ModalidadId))
                    return new(false, "La modalidad elegida ya no existe.");

                // Las puntuaciones ya registradas se validaron contra la modalidad anterior
                if (await _context.Set<Tirada>().AnyAsync(t => t.CompeticionId == id))
                    return new(false, "No se puede cambiar la modalidad: la competición ya tiene tiradas o solicitudes.");
            }

            // El árbitro solo se valida si cambia (así un árbitro dado de baja no impide editar otros datos)
            var arbitroActual = c.Arbitro?.Id;
            if (datos.ArbitroId != arbitroActual)
            {
                if (datos.ArbitroId is { } nuevoId)
                {
                    var error = await ValidarArbitroAsync(nuevoId, id);
                    if (error is not null) return new(false, error);

                    c.Arbitro = await _context.Set<Arbitro>().FirstAsync(a => a.Id == nuevoId);
                }
                else
                {
                    c.Arbitro = null;
                }
            }

            c.FechaCompeticion = datos.Fecha.Date;
            c.Tipo = datos.Tipo;
            c.ModalidadId = datos.ModalidadId;
            c.Observaciones = datos.Observaciones;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
                return new(false, "No se han podido guardar los cambios. Revisa que las observaciones no sean demasiado largas.");
            }

            return new(true, "Cambios guardados.");
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoCompeticion> CambiarEstadoAsync(Guid id, Competicion.EstadoCompeticiones nuevoEstado)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var c = await _context.Set<Competicion>().FirstOrDefaultAsync(x => x.Id == id);
            if (c is null)
                return new(false, "La competición ya no existe. Actualiza el listado.");

            if (c.Estado == nuevoEstado)
                return new(false, $"La competición ya está {Texto(nuevoEstado)}.");

            var permitido = (c.Estado, nuevoEstado) switch
            {
                (Competicion.EstadoCompeticiones.Abierta, Competicion.EstadoCompeticiones.Cerrada) => true,
                (Competicion.EstadoCompeticiones.Cerrada, Competicion.EstadoCompeticiones.Abierta) => true,
                (Competicion.EstadoCompeticiones.Cerrada, Competicion.EstadoCompeticiones.Finalizada) => true,
                _ => false
            };

            if (!permitido)
                return new(false, c.Estado == Competicion.EstadoCompeticiones.Finalizada
                    ? "Una competición finalizada no puede cambiar de estado."
                    : $"No se puede pasar de {Texto(c.Estado)} a {Texto(nuevoEstado)}. Primero hay que cerrarla.");

            c.Estado = nuevoEstado;
            await _context.SaveChangesAsync();

            var mensaje = $"La competición ahora está {Texto(nuevoEstado)}.";

            if (nuevoEstado != Competicion.EstadoCompeticiones.Abierta)
            {
                var pendientes = await _context.Set<Tirada>().CountAsync(t => t.CompeticionId == id && !t.Admitido);
                if (pendientes > 0)
                    mensaje += $" Atención: quedan {pendientes} solicitud(es) sin resolver.";
            }

            return new(true, mensaje);
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoCompeticion> EliminarAsync(Guid id)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var c = await _context.Set<Competicion>().FirstOrDefaultAsync(x => x.Id == id);
            if (c is null)
                return new(false, "La competición ya no existe. Actualiza el listado.");

            if (c.Estado == Competicion.EstadoCompeticiones.Finalizada)
                return new(false, "Una competición finalizada no se puede eliminar.");

            var tiradas = await _context.Set<Tirada>().CountAsync(t => t.CompeticionId == id);
            if (tiradas > 0)
                return new(false, $"La competición tiene {tiradas} tirada(s) o solicitud(es) y no se puede eliminar.");

            _context.Remove(c);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
                return new(false, "No se ha podido eliminar la competición porque tiene datos relacionados.");
            }

            return new(true, "Competición eliminada.");
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<IReadOnlyList<CandidatoInscripcion>> ObtenerCandidatosAsync(Guid competicionId)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var yaInscritos = _context.Set<Tirada>()
                .Where(t => t.CompeticionId == competicionId)
                .Select(t => t.DeportistaId);

            var arbitroIntegranteId = await _context.Set<Competicion>()
                .Where(c => c.Id == competicionId && c.Arbitro != null)
                .Select(c => (Guid?)c.Arbitro!.IntegranteId)
                .FirstOrDefaultAsync();

            return await _context.Set<Deportista>()
                .AsNoTracking()
                .Where(d => d.Integrante!.FechaBaja == null
                            && !yaInscritos.Contains(d.Id)
                            && (arbitroIntegranteId == null || d.IntegranteId != arbitroIntegranteId))
                .OrderBy(d => d.Integrante!.Apellidos).ThenBy(d => d.Integrante!.Nombre)
                .Select(d => new CandidatoInscripcion(
                    d.Id, d.Integrante!.Apellidos + ", " + d.Integrante!.Nombre, d.Categoria))
                .ToListAsync();
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoCompeticion> InscribirAsync(Guid competicionId, Guid deportistaId, int tanda, int puesto)
    {
        await _bloqueo.WaitAsync();
        try
        {
            return await Transaccion.EjecutarAsync(_context,
                () => InscribirInternoAsync(competicionId, deportistaId, tanda, puesto));
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    private async Task<ResultadoCompeticion> InscribirInternoAsync(Guid competicionId, Guid deportistaId, int tanda, int puesto)
    {
        var c = await _context.Set<Competicion>()
            .AsNoTracking()
            .Include(x => x.Arbitro)
            .FirstOrDefaultAsync(x => x.Id == competicionId);

        if (c is null)
            return new(false, "La competición ya no existe. Actualiza el listado.");

        if (c.Estado != Competicion.EstadoCompeticiones.Abierta)
            return new(false, "La competición no está abierta a inscripciones.");

        // Validar fecha límite de inscripción
        if (DateTime.Today > c.FechaLimite.Date)
            return new(false, $"El plazo de inscripción terminó el {c.FechaLimite:dd/MM/yyyy}.");

        var deportista = await _context.Set<Deportista>()
            .AsNoTracking()
            .Include(d => d.Integrante)
            .FirstOrDefaultAsync(d => d.Id == deportistaId);

        if (deportista is null)
            return new(false, "El deportista ya no existe.");

        if (deportista.Integrante?.FechaBaja is not null)
            return new(false, "Ese deportista está dado de baja en la federación.");

        if (c.Arbitro?.IntegranteId == deportista.IntegranteId)
            return new(false, "Ese deportista es el árbitro de esta competición, así que no puede participar.");

        if (await _context.Set<Tirada>().AnyAsync(t => t.CompeticionId == competicionId && t.DeportistaId == deportistaId))
            return new(false, "Ese deportista ya tiene una tirada o solicitud en esta competición.");

        if (tanda < 1)
            return new(false, "Indica una tanda (1 o mayor).");

        if (puesto < 1 || puesto > PuestoMaximo)
            return new(false, $"El puesto debe estar entre 1 y {PuestoMaximo}.");

        var ocupadoPor = await _context.Set<Tirada>()
            .AsNoTracking()
            .Where(t => t.CompeticionId == competicionId && t.Admitido && t.Tanda == tanda && t.Puesto == puesto)
            .Select(t => t.Deportista!.Integrante!.Nombre + " " + t.Deportista!.Integrante!.Apellidos)
            .FirstOrDefaultAsync();

        if (ocupadoPor is not null)
            return new(false, $"El puesto {puesto} de la tanda {tanda} ya lo ocupa {ocupadoPor}.");

        _context.Set<Tirada>().Add(new Tirada
        {
            DeportistaId = deportistaId,
            CompeticionId = competicionId,
            Admitido = true,
            Tanda = tanda,
            Puesto = puesto,
            Puntuacion = 0
        });

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (!Transaccion.EsConflicto(ex))
        {
            System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
            return new(false, "No se ha podido guardar la inscripción.");
        }

        return new(true, $"{deportista.Integrante?.Nombre} {deportista.Integrante?.Apellidos} inscrito: tanda {tanda}, puesto {puesto}.");
    }

    // Reglas para asignar un árbitro: existe, está en activo y no tira en esta competición
    private async Task<string?> ValidarArbitroAsync(Guid arbitroId, Guid? competicionId)
    {
        var arbitro = await _context.Set<Arbitro>()
            .AsNoTracking()
            .Include(a => a.Integrante)
            .FirstOrDefaultAsync(a => a.Id == arbitroId);

        if (arbitro is null)
            return "El árbitro elegido ya no existe.";

        if (arbitro.Integrante?.FechaBaja is not null)
            return "Ese árbitro está dado de baja en la federación.";

        if (competicionId is { } id
            && await _context.Set<Tirada>().AnyAsync(t => t.CompeticionId == id
                                                         && t.Deportista!.IntegranteId == arbitro.IntegranteId))
            return "Ese árbitro participa como deportista en esta competición, así que no puede arbitrarla.";

        return null;
    }

    private static string Texto(Competicion.EstadoCompeticiones estado) => estado switch
    {
        Competicion.EstadoCompeticiones.Abierta => "abierta",
        Competicion.EstadoCompeticiones.Cerrada => "cerrada",
        _ => "finalizada"
    };
}
