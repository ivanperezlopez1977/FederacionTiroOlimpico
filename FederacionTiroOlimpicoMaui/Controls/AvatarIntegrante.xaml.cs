namespace FederacionTiroOlimpicoMaui.Controls;

public partial class AvatarIntegrante : ContentView
{
    public static readonly BindableProperty FotoProperty = BindableProperty.Create(
        nameof(Foto), typeof(byte[]), typeof(AvatarIntegrante), null,
        propertyChanged: (b, _, _) => ((AvatarIntegrante)b).Actualizar());

    // Nombre completo: se usa para las iniciales y para la descripción accesible
    public static readonly BindableProperty NombreProperty = BindableProperty.Create(
        nameof(Nombre), typeof(string), typeof(AvatarIntegrante), string.Empty,
        propertyChanged: (b, _, _) => ((AvatarIntegrante)b).Actualizar());

    public static readonly BindableProperty TamanoProperty = BindableProperty.Create(
        nameof(Tamano), typeof(double), typeof(AvatarIntegrante), 48d,
        propertyChanged: (b, _, _) => ((AvatarIntegrante)b).Actualizar());

    public byte[]? Foto
    {
        get => (byte[]?)GetValue(FotoProperty);
        set => SetValue(FotoProperty, value);
    }

    public string Nombre
    {
        get => (string)GetValue(NombreProperty);
        set => SetValue(NombreProperty, value);
    }

    public double Tamano
    {
        get => (double)GetValue(TamanoProperty);
        set => SetValue(TamanoProperty, value);
    }

    public AvatarIntegrante()
    {
        InitializeComponent();
        Actualizar();
    }

    private void Actualizar()
    {
        var t = Tamano;
        Circulo.WidthRequest = Circulo.HeightRequest = t;

        var nombre = (Nombre ?? string.Empty).Trim();
        SemanticProperties.SetDescription(this, nombre.Length > 0 ? $"Foto de {nombre}" : "Foto del integrante");

        if (Foto is { Length: > 0 } bytes)
        {
            Imagen.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
            Imagen.IsVisible = true;
            EtiquetaIniciales.IsVisible = false;
            Silueta.IsVisible = false;
            return;
        }

        Imagen.Source = null;
        Imagen.IsVisible = false;

        var iniciales = CalcularIniciales(nombre);
        EtiquetaIniciales.Text = iniciales;
        EtiquetaIniciales.FontSize = t * 0.38;
        EtiquetaIniciales.IsVisible = iniciales.Length > 0;

        Silueta.IsVisible = iniciales.Length == 0;
        Cabeza.WidthRequest = Cabeza.HeightRequest = t * 0.38;
        Cabeza.TranslationY = -t * 0.12;
        Cuerpo.WidthRequest = t * 0.72;
        Cuerpo.HeightRequest = t * 0.5;
        Cuerpo.TranslationY = t * 0.38;
    }

    // "Ana García López" → "AG"
    private static string CalcularIniciales(string nombre)
        => string.Concat(nombre
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Take(2)
                .Select(p => char.ToUpperInvariant(p[0])));
}
