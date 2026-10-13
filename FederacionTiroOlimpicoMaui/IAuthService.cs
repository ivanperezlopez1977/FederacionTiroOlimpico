using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.Services;

public interface IAuthService
{
    /// <summary>
    /// Devuelve el Integrante autenticado, o null si usuario/contraseña no son válidos
    /// </summary>
    /// <param name="usuario">Usuario de la aplicación</param>
    /// <param name="password">Contraseña del usuario</param>
    /// <returns></returns>
    Task<Integrante?> LoginAsync(string usuario, string password);
}
