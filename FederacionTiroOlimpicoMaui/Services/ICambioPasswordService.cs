namespace FederacionTiroOlimpicoMaui.Services;

public record ResultadoCambioPassword(bool Correcto, string Mensaje);

public interface ICambioPasswordService
{
    // Cambia la contraseña del integrante si la actual es correcta.
    Task<ResultadoCambioPassword> CambiarAsync(Guid integranteId, string passwordActual, string passwordNueva);
}
