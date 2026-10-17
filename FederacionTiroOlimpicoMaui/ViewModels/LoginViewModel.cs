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
            Password = string.Empty; // no dejar la contraseña en memoria más de lo necesario

            // AppShell define esta ruta como la pantalla principal tras el login
            await Shell.Current.GoToAsync("//principal");
            System.Diagnostics.Debug.WriteLine($"[Login] Ruta actual: {Shell.Current.CurrentState.Location}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Login] {ex}");
            MensajeError = $"Error ({ex.GetType().Name}): {ex.Message}";
        }
        finally
        {
            IniciandoSesion = false;
        }
    }
}
