using CommunityToolkit.Mvvm.ComponentModel;
using FederacionTiroOlimpicoMaui.Services;

namespace FederacionTiroOlimpicoMaui.ViewModels
{
    public partial class InformacionPersonalViewModel : ObservableObject
    {
        [ObservableProperty]
        private string saludo = string.Empty;

        [ObservableProperty]
        private string perfilTexto = string.Empty;

        public InformacionPersonalViewModel(AuthState authState)
        {
            perfilTexto = $"Perfil: {authState.IntegranteActual?.PerfilUsuario}";
        }
    }
}
