using CommunityToolkit.Mvvm.ComponentModel;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.Services;

public partial class AuthState : ObservableObject
{
    [ObservableProperty]
    private Integrante? integranteActual;

    public bool HaIniciadoSesion => IntegranteActual is not null;

    public bool EsAdministrador =>
        IntegranteActual?.PerfilUsuario == Integrante.Perfil.Administrador;

    public bool EsCoordinador =>
        IntegranteActual?.PerfilUsuario is Integrante.Perfil.Administrador
                                          or Integrante.Perfil.Coordinador;

    public void CerrarSesion() => IntegranteActual = null;
}
