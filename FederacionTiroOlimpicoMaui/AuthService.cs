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
        // Solo integrantes activos (sin FechaBaja) pueden entrar
        var integrante = await _context.IntegranteDB
            .FirstOrDefaultAsync(i => i.Usuario == usuario && i.FechaBaja == null);

        if (integrante is null)
            return null;

        // VerificarPassword ya está en tu clase Integrante (compara contra el hash BCrypt)
        return integrante.VerificarPassword(password) ? integrante : null;
    }
}
