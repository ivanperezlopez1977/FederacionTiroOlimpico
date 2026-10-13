namespace FederacionTiroOlimpicoMaui
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            //Punto de inicio de la aplicación, se puede cambiar la ventana principal si es necesario
            return new Window(new AppShell());
        }
    }
}