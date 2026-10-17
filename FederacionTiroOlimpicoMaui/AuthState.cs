using CommunityToolkit.Mvvm.ComponentModel;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.Services;

public partial class AuthState : ObservableObject
{
    [ObservableProperty]
    private Integrante? integranteActual;

    public bool HaIniciadoSesion => IntegranteActual is not null;

    public bool EsDeportista =>
        IntegranteActual?.PerfilUsuario == Integrante.Perfil.Deportista;

    public bool EsDirector =>
        IntegranteActual?.PerfilUsuario == Integrante.Perfil.Director;

    public bool EsCoordinador =>
        IntegranteActual?.PerfilUsuario == Integrante.Perfil.Coordinador;

    public bool EsAdmin =>
        IntegranteActual?.PerfilUsuario == Integrante.Perfil.Administrador;

    public void CerrarSesion() => IntegranteActual = null;
}
