using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FederacionTiroOlimpicoMaui.Services;

namespace FederacionTiroOlimpicoMaui.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly AuthState _authState;

    [ObservableProperty]
    private string usuario = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private string mensajeError = string.Empty;

    [ObservableProperty]
    private bool iniciandoSesion;

    public LoginViewModel(IAuthService authService, AuthState authState)
    {
        _authService = authService;
        _authState = authState;
    }

    [RelayCommand]
    private async Task IniciarSesionAsync()
    {
        if (string.IsNullOrWhiteSpace(Usuario) || string.IsNullOrWhiteSpace(Password))
        {
            MensajeError = "Introduce usuario y contraseña.";
            return;
        }

        try
        {
            IniciandoSesion = true;
            MensajeError = string.Empty;

            var integrante = await _authService.LoginAsync(Usuario, Password);

            if (integrante is null)
            {
                MensajeError = "Usuario o contraseña incorrectos.";
                return;
            }

            _authState.IntegranteActual = integrante;
            Password = string.Empty; // Limpiar la contraseña una vez usada, no dejar en memoria

            // Navegar a la página principal de la aplicación si el usuario es válido.
            await Shell.Current.GoToAsync("//principal");
        }
        catch (Exception ex)
        {
            MensajeError = $"No se pudo conectar: {ex.Message}";
        }
        finally
        {
            IniciandoSesion = false;
        }
    }
}
