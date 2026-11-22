using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;
using Microsoft.EntityFrameworkCore;

namespace FederacionTiroOlimpicoMaui.Services;

public class AuthService : IAuthService
{
    private readonly FederacionTiroOlimpicoContexto _context;

    public AuthService(FederacionTiroOlimpicoContexto context)
    {
        _context = context;
    }

    public async Task<Integrante?> LoginAsync(string usuario, string password)
    {
        // Solo los integrantes de la federación activos (sin FechaBaja) pueden entrar
        // AsNoTracking: la página de login vive toda la sesión y su contexto devolvería la contraseña antigua
        var integrante = await _context.IntegranteDB
            .AsNoTracking()
            .Include(i => i.Deportista)
            .FirstOrDefaultAsync(i => i.Usuario == usuario && i.FechaBaja == null);

        if (integrante is null)
            return null;

        // Compara contra el hash BCrypt
        return integrante.VerificarPassword(password) ? integrante : null;
    }
}
