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
        private string apellidos = string.Empty;

        [ObservableProperty]
        private string email = string.Empty;

        [ObservableProperty]
        private string telefono = string.Empty;

        [ObservableProperty]
        private string direccion = string.Empty;

        [ObservableProperty]
        private string fechaNacimiento = string.Empty;

        [ObservableProperty]
        private string fechaAlta = string.Empty;

        [ObservableProperty]
        private string categoria = string.Empty;


        public InformacionPersonalViewModel(AuthState authState)
        {
            perfilTexto = $"Perfil: {authState.IntegranteActual?.PerfilUsuario}";
            nombre = authState.IntegranteActual?.Nombre ?? string.Empty;
            apellidos = authState.IntegranteActual?.Apellidos ?? string.Empty;
            email = authState.IntegranteActual?.Email ?? string.Empty;
            telefono = authState.IntegranteActual?.Telefono ?? string.Empty;
            direccion = authState.IntegranteActual?.Direccion ?? string.Empty;
            fechaNacimiento = authState.IntegranteActual?.FechaNacimiento.ToString("dd-MM-yyyy") ?? string.Empty;
            fechaAlta = authState.IntegranteActual?.FechaAlta.ToString("dd-MM-yyyy") ?? string.Empty;
            categoria = authState.IntegranteActual is not null && authState.IntegranteActual.Deportista is not null
                ? $"{authState.IntegranteActual.Deportista.Categoria}"
                : "N/A";
        }
    }
}
