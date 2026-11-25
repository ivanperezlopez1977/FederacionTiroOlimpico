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

        [ObservableProperty]
        private byte[]? foto;

        public string NombreAvatar => $"{Nombre} {Apellidos}";

        private readonly AuthState _authState;

        public InformacionPersonalViewModel(AuthState authState)
        {
            _authState = authState;
        }

        // Se llama desde OnAppearing: Shell reutiliza la página entre sesiones
        public void Cargar()
        {
            var integrante = _authState.IntegranteActual;

            PerfilTexto = $"Perfil: {integrante?.PerfilUsuario}";
            Nombre = integrante?.Nombre ?? string.Empty;
            Apellidos = integrante?.Apellidos ?? string.Empty;
            Email = integrante?.Email ?? string.Empty;
            Telefono = integrante?.Telefono ?? string.Empty;
            Direccion = integrante?.Direccion ?? string.Empty;
            FechaNacimiento = integrante?.FechaNacimiento.ToString("dd-MM-yyyy") ?? string.Empty;
            FechaAlta = integrante?.FechaAlta.ToString("dd-MM-yyyy") ?? string.Empty;
            Categoria = integrante?.Deportista?.Categoria.ToString() ?? "N/A";
            Foto = integrante?.Foto;
            OnPropertyChanged(nameof(NombreAvatar));
        }
    }
}
