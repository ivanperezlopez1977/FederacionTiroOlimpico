using FederacionTiroOlimpicoMaui.Services;

namespace FederacionTiroOlimpicoMaui
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            // Tema guardado por el usuario (o el de appsettings.json la primera vez)
            UserAppTheme = Tema.Cargar();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        { 
            return new Window(new AppShell());
        }
    }
}
