using CommunityToolkit.Mvvm.ComponentModel;
using FederacionTiroOlimpicoMaui.Services;

namespace FederacionTiroOlimpicoMaui.ViewModels
{
    public partial class InformacionPersonalViewModel : ObservableObject
    {
        [ObservableProperty]
        private string perfilTexto = string.Empty;

        [ObservableProperty]
        private string nombre = string.Empty;

        [ObservableProperty]
        private string apellido = string.Empty;

        [ObservableProperty]
        private string email = string.Empty;

        [ObservableProperty]
        private string telefono = string.Empty;

        [ObservableProperty]
        private string direccion = string.Empty;

        public InformacionPersonalViewModel(AuthState authState)
        {
            perfilTexto = $"Perfil: {authState.IntegranteActual?.PerfilUsuario}";
            nombre = authState.IntegranteActual?.Nombre ?? string.Empty;
            apellido = authState.IntegranteActual?.Apellidos ?? string.Empty;
            email = authState.IntegranteActual?.Email ?? string.Empty;
            telefono = authState.IntegranteActual?.Telefono ?? string.Empty;
            direccion = authState.IntegranteActual?.Direccion ?? string.Empty;
        }
    }
}
