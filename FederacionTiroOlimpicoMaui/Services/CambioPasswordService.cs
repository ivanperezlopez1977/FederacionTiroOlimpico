using FederacionTiroOlimpicoEntity;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoMaui.Services;

public class CambioPasswordService : ICambioPasswordService
{
    private readonly FederacionTiroOlimpicoContexto _context;

    public CambioPasswordService(FederacionTiroOlimpicoContexto context)
    {
        _context = context;
    }

    public async Task<ResultadoCambioPassword> CambiarAsync(Guid integranteId, string passwordActual, string passwordNueva)
    {
        // Se vuelve a leer de la BD (con seguimiento) en vez de fiarse del Integrante guardado
        // en AuthState: así se comprueba contra el hash real y EF detecta el cambio al guardar.
        var integrante = await _context.IntegranteDB
            .FirstOrDefaultAsync(i => i.Id == integranteId && i.FechaBaja == null);

        if (integrante is null)
            return new(false, "No se ha encontrado tu usuario.");

        if (!integrante.VerificarPassword(passwordActual))
            return new(false, "La contraseña actual no es correcta.");

        integrante.EstablecerPassword(passwordNueva); // genera el hash BCrypt
        await _context.SaveChangesAsync();

        return new(true, "Contraseña cambiada correctamente.");
    }
}
