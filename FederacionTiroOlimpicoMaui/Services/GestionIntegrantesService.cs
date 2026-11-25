using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoMaui.Services;

public class GestionIntegrantesService : IGestionIntegrantesService
{
    private readonly FederacionTiroOlimpicoContexto _context;

    // El DbContext no admite dos operaciones a la vez (p. ej. una búsqueda mientras se escribe
    // y otra que aún no ha terminado): se ejecutan de una en una.
    private readonly SemaphoreSlim _bloqueo = new(1, 1);

    public GestionIntegrantesService(FederacionTiroOlimpicoContexto context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<IntegranteResumen>> BuscarAsync(string texto, bool incluirBajas)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            IQueryable<Integrante> consulta = _context.IntegranteDB.AsNoTracking();

            if (!incluirBajas)
                consulta = consulta.Where(i => i.FechaBaja == null);

            var terminos = (texto ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var t in terminos)
            {
                var termino = t;
                consulta = consulta.Where(i =>
                    i.Nombre.Contains(termino) ||
                    i.Apellidos.Contains(termino) ||
                    i.Usuario.Contains(termino) ||
                    (i.Email != null && i.Email.Contains(termino)));
            }

            var lista = await consulta
                .Include(i => i.Deportista)
                .OrderBy(i => i.Apellidos).ThenBy(i => i.Nombre)
                .ToListAsync();

            return lista
                .Select(i => new IntegranteResumen(
                    i.Id, i.Nombre, i.Apellidos, i.Usuario, i.PerfilUsuario,
                    i.Deportista?.Categoria, i.FechaBaja, i.Foto))
                .ToList();
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<DatosIntegrante?> ObtenerAsync(Guid id)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var i = await _context.IntegranteDB
                .AsNoTracking()
                .Include(x => x.Deportista)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (i is null) return null;

            return new DatosIntegrante(
                i.Nombre, i.Apellidos, i.Usuario, i.PerfilUsuario, i.FechaNacimiento,
                i.Direccion, i.Telefono, i.Email,
                i.Deportista?.Categoria ?? Deportista.CategoriaDeportiva.Junior,
                i.Foto);
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoIntegrante> CrearAsync(DatosIntegrante datos, string password)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            // Se comprueba contra TODOS los integrantes, también los dados de baja:
            // un nombre de usuario antiguo no debe reutilizarse.
            if (await _context.IntegranteDB.AnyAsync(i => i.Usuario == datos.Usuario))
                return new(false, $"Ya existe un usuario llamado «{datos.Usuario}». Elige otro.");

            var integrante = new Integrante
            {
                Nombre = datos.Nombre,
                Apellidos = datos.Apellidos,
                Usuario = datos.Usuario,
                PerfilUsuario = datos.Perfil,
                FechaNacimiento = datos.FechaNacimiento,
                Direccion = datos.Direccion,
                Telefono = datos.Telefono,
                Email = datos.Email,
                Foto = datos.Foto,
                FechaAlta = DateTime.Today
            };
            integrante.EstablecerPassword(password);   // guarda el hash BCrypt, nunca la contraseña

            // Todo integrante es además deportista. Los Id (Guid) los genera C#, así que la
            // clave foránea se puede rellenar antes de guardar.
            var deportista = new Deportista
            {
                IntegranteId = integrante.Id,
                Categoria = datos.Categoria
            };

            _context.IntegranteDB.Add(integrante);
            _context.Set<Deportista>().Add(deportista);

            try
            {
                // Un único SaveChanges = una sola transacción: se crean los dos registros o ninguno.
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Integrantes] {ex}");
                return new(false, "No se ha podido guardar el alta. Revisa que el usuario no exista ya y que los textos no sean demasiado largos.");
            }

            return new(true, $"Alta realizada: {datos.Nombre} {datos.Apellidos} (usuario «{datos.Usuario}»).");
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoIntegrante> ActualizarAsync(Guid id, DatosIntegrante datos, string? nuevaPassword, Guid idActual)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var integrante = await _context.IntegranteDB
                .Include(i => i.Deportista)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (integrante is null)
                return new(false, "El integrante ya no existe. Actualiza el listado.");

            // Un Director no puede quitarse a sí mismo el perfil: se quedaría sin acceso a esta pantalla.
            if (id == idActual && datos.Perfil != integrante.PerfilUsuario)
                return new(false, "No puedes cambiar tu propio perfil.");

            if (await _context.IntegranteDB.AnyAsync(i => i.Usuario == datos.Usuario && i.Id != id))
                return new(false, $"Ya existe otro usuario llamado «{datos.Usuario}». Elige otro.");

            integrante.Nombre = datos.Nombre;
            integrante.Apellidos = datos.Apellidos;
            integrante.Usuario = datos.Usuario;
            integrante.PerfilUsuario = datos.Perfil;
            integrante.FechaNacimiento = datos.FechaNacimiento;
            integrante.Direccion = datos.Direccion;
            integrante.Telefono = datos.Telefono;
            integrante.Email = datos.Email;
            integrante.Foto = datos.Foto;

            if (!string.IsNullOrEmpty(nuevaPassword))
                integrante.EstablecerPassword(nuevaPassword);

            if (integrante.Deportista is null)
            {
                // Integrante anterior a esta pantalla que no tenía ficha de deportista
                _context.Set<Deportista>().Add(new Deportista { IntegranteId = id, Categoria = datos.Categoria });
            }
            else
            {
                integrante.Deportista.Categoria = datos.Categoria;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Integrantes] {ex}");
                return new(false, "No se han podido guardar los cambios. Revisa que el usuario no exista ya y que los textos no sean demasiado largos.");
            }

            return new(true, $"Cambios guardados: {datos.Nombre} {datos.Apellidos}.");
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoIntegrante> DarDeBajaAsync(Guid id, Guid idActual)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            if (id == idActual)
                return new(false, "No puedes darte de baja a ti mismo.");

            var integrante = await _context.IntegranteDB
                .Include(i => i.Deportista)
                .Include(i => i.Arbitro)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (integrante is null)
                return new(false, "El integrante ya no existe. Actualiza el listado.");

            if (integrante.FechaBaja is not null)
                return new(false, "Este integrante ya está dado de baja.");

            var nombre = $"{integrante.Nombre} {integrante.Apellidos}";

            // ¿Tiene competiciones? Como deportista (cualquier tirada, también una solicitud
            // pendiente) o como árbitro asignado a alguna competición.
            var tieneTiradas = await _context.Set<Tirada>()
                .AnyAsync(t => t.Deportista.IntegranteId == id);

            var esArbitroDeCompeticion = await _context.Set<Competicion>()
                .AnyAsync(c => c.Arbitro != null && c.Arbitro.IntegranteId == id);

            try
            {
                if (tieneTiradas || esArbitroDeCompeticion)
                {
                    // Baja lógica: se conserva el historial de competiciones
                    integrante.FechaBaja = DateTime.Today;
                    await _context.SaveChangesAsync();
                    return new(true, $"{nombre} tiene competiciones: se ha registrado su baja con fecha de hoy y se conserva su historial.");
                }

                // Sin competiciones: se elimina de la base de datos con sus fichas
                if (integrante.Arbitro is not null) _context.Remove(integrante.Arbitro);
                if (integrante.Deportista is not null) _context.Remove(integrante.Deportista);
                _context.Remove(integrante);

                await _context.SaveChangesAsync();
                return new(true, $"{nombre} no tenía competiciones: se ha eliminado de la base de datos.");
            }
            catch (DbUpdateException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Integrantes] {ex}");
                return new(false, "No se ha podido completar la baja porque el integrante tiene datos relacionados.");
            }
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public async Task<ResultadoIntegrante> ReactivarAsync(Guid id)
    {
        await _bloqueo.WaitAsync();
        try
        {
            _context.ChangeTracker.Clear();

            var integrante = await _context.IntegranteDB.FirstOrDefaultAsync(i => i.Id == id);
            if (integrante is null)
                return new(false, "El integrante ya no existe. Actualiza el listado.");

            if (integrante.FechaBaja is null)
                return new(false, "Este integrante ya está activo.");

            integrante.FechaBaja = null;
            await _context.SaveChangesAsync();
            return new(true, $"{integrante.Nombre} {integrante.Apellidos} vuelve a estar activo.");
        }
        finally
        {
            _bloqueo.Release();
        }
    }
}
