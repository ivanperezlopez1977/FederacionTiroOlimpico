using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.Services;

public interface IAuthService
{
    // Devuelve el Integrante autenticado, o null si usuario/contraseña no son válidos
    Task<Integrante?> LoginAsync(string usuario, string password);
}
