using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FederacionTiroOlimpicoMaui.Services;

namespace FederacionTiroOlimpicoMaui.ViewModels;

public partial class CambiarPasswordViewModel : ObservableObject
{
    // BCrypt solo usa los primeros 72 bytes: más largo no aporta seguridad.
    public const int LongitudMinima = 8;
    public const int LongitudMaxima = 72;

    private readonly ICambioPasswordService _servicio;
    private readonly AuthState _authState;

    [ObservableProperty] private string passwordActual = string.Empty;
    [ObservableProperty] private string passwordNueva = string.Empty;
    [ObservableProperty] private string passwordConfirmacion = string.Empty;
    [ObservableProperty] private string mensajeError = string.Empty;
    [ObservableProperty] private string mensajeOk = string.Empty;
    [ObservableProperty] private bool ocupado;

    public CambiarPasswordViewModel(ICambioPasswordService servicio, AuthState authState)
    {
        _servicio = servicio;
        _authState = authState;
    }

    // Se llama desde OnAppearing para que la pantalla siempre se abra limpia.
    public void Limpiar()
    {
        PasswordActual = PasswordNueva = PasswordConfirmacion = string.Empty;
        MensajeError = MensajeOk = string.Empty;
    }

    [RelayCommand]
    private async Task CambiarAsync()
    {
        MensajeError = MensajeOk = string.Empty;

        var integrante = _authState.IntegranteActual;
        if (integrante is null)
        {
            MensajeError = "No hay ninguna sesión iniciada.";
            return;
        }

        if (string.IsNullOrEmpty(PasswordActual) || string.IsNullOrEmpty(PasswordNueva) || string.IsNullOrEmpty(PasswordConfirmacion))
        {
            MensajeError = "Rellena los tres campos.";
            return;
        }

        if (PasswordNueva.Length < LongitudMinima)
        {
            MensajeError = $"La contraseña nueva debe tener al menos {LongitudMinima} caracteres.";
            return;
        }

        if (PasswordNueva != PasswordConfirmacion)
        {
            MensajeError = "La contraseña nueva y su confirmación no coinciden.";
            return;
        }

        if (PasswordNueva == PasswordActual)
        {
            MensajeError = "La contraseña nueva debe ser distinta de la actual.";
            return;
        }

        try
        {
            Ocupado = true;
            var resultado = await _servicio.CambiarAsync(integrante.Id, PasswordActual, PasswordNueva);

            if (resultado.Correcto)
            {
                // No dejar las contraseñas en memoria ni en los campos
                PasswordActual = PasswordNueva = PasswordConfirmacion = string.Empty;
                MensajeOk = resultado.Mensaje;
            }
            else
            {
                MensajeError = resultado.Mensaje;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[CambiarPassword] {ex}");
            MensajeError = $"No se ha podido cambiar la contraseña ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }
}
