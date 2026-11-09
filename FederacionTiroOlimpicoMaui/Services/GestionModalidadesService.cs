using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoMaui.Services;

public class GestionModalidadesService : IGestionModalidadesService
{
    private readonly FederacionTiroOlimpicoContexto _context;

    // El DbContext no admite dos operaciones a la vez: se ejecutan de una en una.
    private readonly SemaphoreSlim _bloqueo = new(1, 1);

    public GestionModalidadesService(FederacionTiroOlimpicoContexto context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<ModalidadResumen>> BuscarAsync(string texto)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            IQueryable<Modalidad> consulta = _context.Set<Modalidad>().AsNoTracking();

            var terminos = (texto ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var t in terminos)
            {
                var termino = t;
                consulta = consulta.Where(m =>
                    m.Nombre.Contains(termino) ||
                    (m.TipoArma != null && m.TipoArma.Contains(termino)) ||
                    (m.Descripcion != null && m.Descripcion.Contains(termino)));
            }

            var modalidades = await consulta.OrderBy(m => m.Nombre).ToListAsync();

            // Nº de competiciones que usan cada modalidad (una sola consulta)
            var usos = await _context.Set<Competicion>().Select(c => c.ModalidadId).ToListAsync();
            var porModalidad = usos.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());

            return modalidades
                .Select(m => new ModalidadResumen(
                    m.Id, m.Nombre, m.TipoArma, m.NumeroSeries, m.DisparosSerie,
                    m.PuntuacionMaxima, m.Olimpica == true, porModalidad.GetValueOrDefault(m.Id)))
                .ToList();
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<DatosModalidad?> ObtenerAsync(Guid id)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var m = await _context.Set<Modalidad>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            return m is null
                ? null
                : new DatosModalidad(m.Nombre, m.Descripcion, m.Observaciones, m.TipoArma,
                                     m.NumeroSeries, m.DisparosSerie, m.PuntuacionMaxima, m.Olimpica == true);
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoModalidad> CrearAsync(DatosModalidad datos)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            if (await ExisteNombreAsync(datos.Nombre, null))
                return new(false, $"Ya existe una modalidad llamada «{datos.Nombre}».");

            _context.Set<Modalidad>().Add(new Modalidad
            {
                Nombre = datos.Nombre,
                Descripcion = datos.Descripcion,
                Observaciones = datos.Observaciones,
                TipoArma = datos.TipoArma,
                NumeroSeries = datos.NumeroSeries,
                DisparosSerie = datos.DisparosSerie,
                PuntuacionMaxima = datos.PuntuacionMaxima,
                Olimpica = datos.Olimpica
            });

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Modalidades] {ex}");
                return new(false, "No se ha podido guardar la modalidad. Revisa que los textos no sean demasiado largos.");
            }

            return new(true, $"Modalidad «{datos.Nombre}» creada.");
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoModalidad> ActualizarAsync(Guid id, DatosModalidad datos)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var m = await _context.Set<Modalidad>().FirstOrDefaultAsync(x => x.Id == id);
            if (m is null)
                return new(false, "La modalidad ya no existe. Actualiza el listado.");

            if (await ExisteNombreAsync(datos.Nombre, id))
                return new(false, $"Ya existe otra modalidad llamada «{datos.Nombre}».");

            m.Nombre = datos.Nombre;
            m.Descripcion = datos.Descripcion;
            m.Observaciones = datos.Observaciones;
            m.TipoArma = datos.TipoArma;
            m.NumeroSeries = datos.NumeroSeries;
            m.DisparosSerie = datos.DisparosSerie;
            m.PuntuacionMaxima = datos.PuntuacionMaxima;
            m.Olimpica = datos.Olimpica;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Modalidades] {ex}");
                return new(false, "No se han podido guardar los cambios. Revisa que los textos no sean demasiado largos.");
            }

            return new(true, $"Cambios guardados: «{datos.Nombre}».");
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoModalidad> EliminarAsync(Guid id)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var m = await _context.Set<Modalidad>().FirstOrDefaultAsync(x => x.Id == id);
            if (m is null)
                return new(false, "La modalidad ya no existe. Actualiza el listado.");

            var competiciones = await _context.Set<Competicion>().CountAsync(c => c.ModalidadId == id);
            if (competiciones > 0)
                return new(false, $"«{m.Nombre}» se usa en {competiciones} competición(es) y no se puede eliminar.");

            _context.Remove(m);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Modalidades] {ex}");
                return new(false, "No se ha podido eliminar la modalidad porque tiene datos relacionados.");
            }

            return new(true, $"Modalidad «{m.Nombre}» eliminada.");
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    // Nombre repetido (sin distinguir mayúsculas; en MySQL la comparación ya es insensible por defecto)
    private Task<bool> ExisteNombreAsync(string nombre, Guid? excepto)
        => _context.Set<Modalidad>().AnyAsync(m => m.Nombre == nombre && (excepto == null || m.Id != excepto));
}
