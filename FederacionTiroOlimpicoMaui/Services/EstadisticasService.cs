using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoMaui.Services;

public class EstadisticasService : IEstadisticasService
{
    public const int UltimoTramo = 4;   // «4 o más»

    private readonly FederacionTiroOlimpicoContexto _context;

    // El DbContext no admite dos operaciones a la vez: se ejecutan de una en una.
    private readonly SemaphoreSlim _bloqueo = new(1, 1);

    public EstadisticasService(FederacionTiroOlimpicoContexto context)
    {
        _context = context;
    }

    public async Task<EstadisticasDeportistas> ObtenerAsync()
    {
        await _bloqueo.WaitAsync();
        try
        {
            var deportistas = await _context.DeportistaDB
                .AsNoTracking()
                .Where(d => d.Integrante!.FechaBaja == null)
                .Select(d => new { d.Id, d.Categoria })
                .ToListAsync();

            // Distinct: una inscripción repetida cuenta una sola vez
            var inscripciones = await _context.TiradaDB
                .AsNoTracking()
                .Where(t => t.Admitido && t.Deportista!.Integrante!.FechaBaja == null)
                .Select(t => new
                {
                    t.DeportistaId,
                    t.CompeticionId,
                    t.Competicion!.ModalidadId,
                    Modalidad = t.Competicion.Modalidad!.Nombre
                })
                .Distinct()
                .ToListAsync();

            var porDeportista = inscripciones.GroupBy(i => i.DeportistaId).ToDictionary(g => g.Key, g => g.Count());

            var tramos = new int[UltimoTramo + 1];
            foreach (var d in deportistas)
                tramos[Math.Min(porDeportista.GetValueOrDefault(d.Id), UltimoTramo)]++;

            return new EstadisticasDeportistas(
                deportistas.Count,
                porDeportista.Count,
                inscripciones.Count,
                Enum.GetValues<Deportista.CategoriaDeportiva>().ToDictionary(c => c, c => deportistas.Count(d => d.Categoria == c)),
                tramos,
                inscripciones
                    .GroupBy(i => new { i.ModalidadId, i.Modalidad })
                    .Select(g => new ValorEstadistica(g.Key.Modalidad, g.Select(i => i.DeportistaId).Distinct().Count()))
                    .OrderByDescending(v => v.Valor).ThenBy(v => v.Etiqueta)
                    .ToList());
        }
        finally
        {
            _bloqueo.Release();
        }
    }
}
