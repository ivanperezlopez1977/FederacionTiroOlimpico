using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoMaui.Services;

public class GestionArbitrosService : IGestionArbitrosService
{
    private readonly FederacionTiroOlimpicoContexto _context;

    // El DbContext no admite dos operaciones a la vez: se ejecutan de una en una.
    private readonly SemaphoreSlim _bloqueo = new(1, 1);

    public GestionArbitrosService(FederacionTiroOlimpicoContexto context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<ArbitroResumen>> BuscarAsync(string texto)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            IQueryable<Arbitro> consulta = _context.Set<Arbitro>().AsNoTracking();

            var terminos = (texto ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var t in terminos)
            {
                var termino = t;
                consulta = consulta.Where(a =>
                    a.Integrante!.Nombre.Contains(termino) ||
                    a.Integrante!.Apellidos.Contains(termino) ||
                    a.Integrante!.Usuario.Contains(termino) ||
                    (a.LicenciaFederativaNacional != null && a.LicenciaFederativaNacional.Contains(termino)) ||
                    (a.LicenciaFederativaInternacional != null && a.LicenciaFederativaInternacional.Contains(termino)));
            }

            var arbitros = await consulta
                .Include(a => a.Integrante)
                .OrderBy(a => a.Integrante!.Apellidos).ThenBy(a => a.Integrante!.Nombre)
                .ToListAsync();

            // Nº de competiciones de cada árbitro (una sola consulta)
            var asignaciones = await _context.Set<Competicion>()
                .Where(c => c.Arbitro != null)
                .Select(c => c.Arbitro!.Id)
                .ToListAsync();
            var porArbitro = asignaciones.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());

            return arbitros
                .Select(a => new ArbitroResumen(
                    a.Id,
                    a.Integrante?.Nombre ?? string.Empty,
                    a.Integrante?.Apellidos ?? string.Empty,
                    a.Integrante?.Usuario ?? string.Empty,
                    a.AltaArbitro,
                    a.LicenciaFederativaNacional,
                    a.LicenciaFederativaInternacional,
                    a.Integrante?.FechaBaja,
                    porArbitro.GetValueOrDefault(a.Id)))
                .ToList();
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<DatosArbitro?> ObtenerAsync(Guid arbitroId)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var a = await _context.Set<Arbitro>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == arbitroId);
            return a is null
                ? null
                : new DatosArbitro(a.AltaArbitro, a.LicenciaFederativaNacional, a.LicenciaFederativaInternacional);
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<IReadOnlyList<CandidatoArbitro>> ObtenerCandidatosAsync()
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var arbitros = _context.Set<Arbitro>();

            return await _context.IntegranteDB
                .AsNoTracking()
                .Where(i => i.FechaBaja == null && !arbitros.Any(a => a.IntegranteId == i.Id))
                .OrderBy(i => i.Apellidos).ThenBy(i => i.Nombre)
                .Select(i => new CandidatoArbitro(i.Id, i.Nombre, i.Apellidos, i.Usuario))
                .ToListAsync();
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoArbitro> CrearAsync(Guid integranteId, DatosArbitro datos)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var integrante = await _context.IntegranteDB.AsNoTracking().FirstOrDefaultAsync(i => i.Id == integranteId);
            if (integrante is null)
                return new(false, "El integrante ya no existe.");

            if (integrante.FechaBaja is not null)
                return new(false, "Ese integrante está dado de baja.");

            if (await _context.Set<Arbitro>().AnyAsync(a => a.IntegranteId == integranteId))
                return new(false, "Ese integrante ya es árbitro.");

            _context.Set<Arbitro>().Add(new Arbitro
            {
                IntegranteId = integranteId,
                AltaArbitro = datos.AltaArbitro,
                LicenciaFederativaNacional = datos.LicenciaNacional,
                LicenciaFederativaInternacional = datos.LicenciaInternacional
            });

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Árbitros] {ex}");
                return new(false, "No se ha podido guardar el árbitro. Revisa que las licencias no sean demasiado largas.");
            }

            return new(true, $"{integrante.Nombre} {integrante.Apellidos} ya es árbitro.");
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoArbitro> ActualizarAsync(Guid arbitroId, DatosArbitro datos)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var arbitro = await _context.Set<Arbitro>()
                .Include(a => a.Integrante)
                .FirstOrDefaultAsync(a => a.Id == arbitroId);

            if (arbitro is null)
                return new(false, "El árbitro ya no existe. Actualiza el listado.");

            arbitro.AltaArbitro = datos.AltaArbitro;
            arbitro.LicenciaFederativaNacional = datos.LicenciaNacional;
            arbitro.LicenciaFederativaInternacional = datos.LicenciaInternacional;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Árbitros] {ex}");
                return new(false, "No se han podido guardar los cambios. Revisa que las licencias no sean demasiado largas.");
            }

            return new(true, $"Cambios guardados: {arbitro.Integrante?.Nombre} {arbitro.Integrante?.Apellidos}.");
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoArbitro> EliminarAsync(Guid arbitroId)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var arbitro = await _context.Set<Arbitro>()
                .Include(a => a.Integrante)
                .FirstOrDefaultAsync(a => a.Id == arbitroId);

            if (arbitro is null)
                return new(false, "El árbitro ya no existe. Actualiza el listado.");

            var nombre = $"{arbitro.Integrante?.Nombre} {arbitro.Integrante?.Apellidos}";

            var competiciones = await _context.Set<Competicion>()
                .CountAsync(c => c.Arbitro != null && c.Arbitro.Id == arbitroId);

            if (competiciones > 0)
                return new(false, $"{nombre} es el árbitro de {competiciones} competición(es). " +
                                  "Asigna otro árbitro desde «Gestionar competiciones» (Modificar) antes de quitarle esta condición.");

            _context.Remove(arbitro);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Árbitros] {ex}");
                return new(false, "No se ha podido quitar la condición de árbitro porque tiene datos relacionados.");
            }

            return new(true, $"{nombre} ya no es árbitro (sigue siendo integrante de la federación).");
        }
        finally
        {
            _bloqueo.Release();
        }
    }
}
