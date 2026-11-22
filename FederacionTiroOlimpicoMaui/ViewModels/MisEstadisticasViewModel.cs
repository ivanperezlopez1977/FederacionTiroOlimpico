using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FederacionTiroOlimpicoMaui.Services;

namespace FederacionTiroOlimpicoMaui.ViewModels;

public record PuntoGrafico(double Valor, string Etiqueta, string Detalle);

public record PanelModalidad(
    string Titulo,
    string Media,
    string Mejor,
    string Tiradas,
    string Comparacion,
    IReadOnlyList<PuntoGrafico> Puntos,
    double? Referencia,
    string TextoReferencia);

public partial class MisEstadisticasViewModel : ObservableObject
{
    private static readonly CultureInfo Es = new("es-ES");

    private readonly IEstadisticasPersonalesService _servicio;
    private readonly AuthState _authState;
    private int _carga;

    [ObservableProperty] private IReadOnlyList<PanelModalidad> modalidades = [];
    [ObservableProperty] private int competiciones;
    [ObservableProperty] private int tiradasPuntuadas;
    [ObservableProperty] private int pendientesDePuntuar;
    [ObservableProperty] private string mensaje = "Cargando...";
    [ObservableProperty] private bool mostrarMensaje = true;
    [ObservableProperty] private bool hayDatos;
    [ObservableProperty] private bool ocupado;

    public MisEstadisticasViewModel(IEstadisticasPersonalesService servicio, AuthState authState)
    {
        _servicio = servicio;
        _authState = authState;
    }

    // Se llama desde OnAppearing: Shell reutiliza la página entre sesiones
    public async Task CargarAsync()
    {
        var carga = ++_carga;

        Modalidades = [];
        HayDatos = false;
        MostrarMensaje = true;
        Mensaje = "Cargando...";

        var integrante = _authState.IntegranteActual;
        if (integrante is null)
        {
            Mensaje = "No hay ninguna sesión iniciada.";
            return;
        }

        try
        {
            Ocupado = true;
            var e = await _servicio.ObtenerAsync(integrante.Id);
            if (carga != _carga) return;

            if (e is null)
            {
                Mensaje = "Tu usuario no tiene ficha de deportista, así que no hay estadísticas que mostrar.";
                return;
            }

            Competiciones = e.Competiciones;
            TiradasPuntuadas = e.TiradasPuntuadas;
            PendientesDePuntuar = e.PendientesDePuntuar;
            Modalidades = e.PorModalidad.Select(CrearPanel).ToList();
            HayDatos = true;

            Mensaje = e.Competiciones == 0
                ? "Todavía no estás admitido en ninguna competición."
                : "Todavía no tienes tiradas puntuadas.";
            MostrarMensaje = Modalidades.Count == 0;
        }
        catch (Exception ex)
        {
            if (carga != _carga) return;

            System.Diagnostics.Debug.WriteLine($"[MisEstadísticas] {ex}");
            Mensaje = $"No se han podido cargar tus estadísticas ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            if (carga == _carga) Ocupado = false;
        }
    }

    private static PanelModalidad CrearPanel(EstadisticaModalidad m)
    {
        var media = m.Tiradas.Average(t => t.Puntuacion);
        var maximo = m.PuntuacionMaxima is { } x ? $" / {x}" : string.Empty;

        // La federación incluye tus propias tiradas: con menos de dos ajenas no hay con quién comparar
        var comparacion = m.MediaFederacion is { } f && m.TiradasFederacion > m.Tiradas.Count
            ? $"Media de la federación en esta modalidad: {f.ToString("0.0", Es)} ({m.TiradasFederacion} tiradas). " +
              (Math.Abs(media - f) < 0.05 ? "Estás en la media."
               : $"Tu media está {Math.Abs(media - f).ToString("0.0", Es)} puntos {(media > f ? "por encima" : "por debajo")}.")
            : "Aún no hay tiradas de otros deportistas para comparar.";

        return new PanelModalidad(
            m.Modalidad,
            media.ToString("0.0", Es),
            m.Tiradas.Max(t => t.Puntuacion) + maximo,
            m.Tiradas.Count.ToString(),
            comparacion,
            m.Tiradas.Select(t => new PuntoGrafico(
                t.Puntuacion,
                t.Fecha.ToString("d MMM yy", Es),
                $"{t.Puntuacion}{maximo} puntos · {t.Fecha.ToString("d MMM yyyy", Es)}, {MisCompeticionesViewModel.Separar(t.Tipo.ToString())}"))
                .ToList(),
            m.TiradasFederacion > m.Tiradas.Count ? m.MediaFederacion : null,
            m.MediaFederacion is { } r ? $"Media federación {r.ToString("0.0", Es)}" : string.Empty);
    }
}
