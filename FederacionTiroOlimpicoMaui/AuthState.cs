using CommunityToolkit.Mvvm.ComponentModel;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.Services;

// Singleton registrado en DI — vive mientras la app esté abierta.
// Los ViewModels pueden leer esto para saber quién está logueado
// y qué puede hacer (p.ej. ocultar botones según PerfilUsuario).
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
