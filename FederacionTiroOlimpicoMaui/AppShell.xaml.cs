namespace FederacionTiroOlimpicoMaui;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Pantallas de detalle que se apilan sobre otra (el botón «Volver» regresa a ella)
        Routing.RegisterRoute("gestion-tiradas", typeof(Views.GestionTiradasPage));
    }
}
