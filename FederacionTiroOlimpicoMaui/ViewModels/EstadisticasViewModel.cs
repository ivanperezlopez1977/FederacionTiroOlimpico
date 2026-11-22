using CommunityToolkit.Mvvm.ComponentModel;
using FederacionTiroOlimpicoMaui.Services;

namespace FederacionTiroOlimpicoMaui.ViewModels;

public record BarraGrafico(string Etiqueta, int Valor, string Detalle);

public record PanelGrafico(string Titulo, string Subtitulo, IReadOnlyList<BarraGrafico> Barras)
{
    public bool SinDatos => Barras.Count == 0;
    public bool ConDatos => !SinDatos;
}

public partial class EstadisticasViewModel : ObservableObject
{
    private const int ModalidadesVisibles = 6;

    private readonly IEstadisticasService _servicio;
    private readonly AuthState _authState;
    private int _carga;

    [ObservableProperty] private IReadOnlyList<PanelGrafico> paneles = [];
    [ObservableProperty] private int deportistas;
    [ObservableProperty] private int conInscripcion;
    [ObservableProperty] private int inscripciones;
    [ObservableProperty] private string mensaje = "Cargando...";
    [ObservableProperty] private bool mostrarMensaje = true;
    [ObservableProperty] private bool hayDatos;
    [ObservableProperty] private bool ocupado;

    public EstadisticasViewModel(IEstadisticasService servicio, AuthState authState)
    {
        _servicio = servicio;
        _authState = authState;
    }

    // Se llama desde OnAppearing
    public async Task CargarAsync()
    {
        var carga = ++_carga;

        Paneles = [];
        HayDatos = false;
        MostrarMensaje = true;
        Mensaje = "Cargando...";

        if (!_authState.EsDirector)
        {
            Mensaje = "Esta pantalla es solo para la dirección.";
            return;
        }

        try
        {
            Ocupado = true;
            var e = await _servicio.ObtenerAsync();
            if (carga != _carga) return;

            if (e.Deportistas == 0)
            {
                Mensaje = "Todavía no hay deportistas en activo.";
                return;
            }

            Deportistas = e.Deportistas;
            ConInscripcion = e.ConInscripcion;
            Inscripciones = e.Inscripciones;
            Paneles = CrearPaneles(e);

            HayDatos = true;
            MostrarMensaje = false;
        }
        catch (Exception ex)
        {
            if (carga != _carga) return;

            System.Diagnostics.Debug.WriteLine($"[Estadísticas] {ex}");
            Mensaje = $"No se han podido cargar las estadísticas ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            if (carga == _carga) Ocupado = false;
        }
    }

    private static IReadOnlyList<PanelGrafico> CrearPaneles(EstadisticasDeportistas e)
    {
        BarraGrafico Barra(string etiqueta, int valor) => new(etiqueta, valor,
            $"{valor} de {e.Deportistas} deportistas ({100.0 * valor / e.Deportistas:0} %) · {etiqueta}");   // la cifra primero: si no cabe, se recorta el nombre

        var ultimo = e.PorNumeroDeCompeticiones.Count - 1;
        string Tramo(int n) => n == 0 ? "Ninguna"
            : n == ultimo ? $"{n} o más"
            : n == 1 ? "1 competición"
            : $"{n} competiciones";

        var totalModalidades = e.PorModalidad.Count;

        return new PanelGrafico[]
        {
            new("Deportistas por categoría", "Número de deportistas en activo",
                e.PorCategoria.OrderBy(p => p.Key).Select(p => Barra(p.Key.ToString(), p.Value)).ToList()),

            new("Competiciones por deportista", "Deportistas según las competiciones en las que están admitidos",
                e.PorNumeroDeCompeticiones.Select((valor, n) => Barra(Tramo(n), valor)).ToList()),

            new("Deportistas por modalidad",
                totalModalidades > ModalidadesVisibles
                    ? $"Las {ModalidadesVisibles} con más deportistas, de {totalModalidades}"
                    : "Deportistas admitidos en cada modalidad",
                e.PorModalidad.Take(ModalidadesVisibles).Select(v => Barra(v.Etiqueta, v.Valor)).ToList())
        };
    }
}
