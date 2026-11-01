using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.ViewModels;

// Una fila de tirada dentro de una competición
public class TiradaFila
{
    public string Descripcion { get; init; } = string.Empty;   // "Tanda 2, puesto 14"
    public string Puntuacion { get; init; } = string.Empty;    // "372 / 400"

    // true = solicitud de alta todavía sin admitir (no es un resultado conseguido)
    public bool Pendiente { get; init; }
    public bool Admitida => !Pendiente;
}

// Una competición en la que ha participado el deportista, con sus tiradas
public class CompeticionParticipada
{
    public string Titulo { get; init; } = string.Empty;        // nombre de la modalidad
    public string Detalle { get; init; } = string.Empty;       // "12 may 2026, Final regional"
    public string Estado { get; init; } = string.Empty;        // "Finalizada"
    public IReadOnlyList<TiradaFila> Tiradas { get; init; } = [];
    public DateTime Fecha { get; init; }
}

public partial class MisCompeticionesViewModel : ObservableObject
{
    private static readonly CultureInfo Es = new("es-ES");

    private readonly ICompeticionesDeportistaService _servicio;
    private readonly AuthState _authState;

    [ObservableProperty] private string resumen = string.Empty;
    [ObservableProperty] private string mensaje = "Cargando...";
    [ObservableProperty] private bool ocupado;
    [ObservableProperty] private bool mostrarMensaje = true;

    public ObservableCollection<CompeticionParticipada> Competiciones { get; } = new();

    public MisCompeticionesViewModel(ICompeticionesDeportistaService servicio, AuthState authState)
    {
        _servicio = servicio;
        _authState = authState;
    }

    // Se llama desde OnAppearing: si se registra una tirada nueva, al volver a la pantalla se ve.
    public async Task CargarAsync()
    {
        var integrante = _authState.IntegranteActual;
        Competiciones.Clear();
        MostrarMensaje = true;
        System.Diagnostics.Debug.WriteLine($"[MisCompeticiones] Cargando para {integrante?.Usuario ?? "(sin sesión)"}");

        if (integrante is null)
        {
            Mensaje = "No hay ninguna sesión iniciada.";
            Resumen = string.Empty;
            return;
        }

        try
        {
            Ocupado = true;
            Mensaje = "Cargando...";

            if (!await _servicio.EsDeportistaAsync(integrante.Id))
            {
                Resumen = string.Empty;
                Mensaje = "Tu usuario no tiene ficha de deportista, así que no hay competiciones que mostrar.";
                return;
            }

            var tiradas = await _servicio.ObtenerTiradasAsync(integrante.Id);

            var grupos = tiradas
                .Where(t => t.Competicion is not null)
                .GroupBy(t => t.Competicion!)
                .OrderByDescending(g => g.Key.FechaCompeticion);

            foreach (var g in grupos)
            {
                var c = g.Key;
                var max = c.Modalidad?.PuntuacionMaxima;

                Competiciones.Add(new CompeticionParticipada
                {
                    Titulo = c.Modalidad?.Nombre ?? "Competición",
                    Detalle = $"{c.FechaCompeticion.ToString("d MMM yyyy", Es)}, {Separar(c.Tipo.ToString())}",
                    Estado = c.Estado.ToString(),
                    Fecha = c.FechaCompeticion,
                    Tiradas = g.OrderBy(t => t.Tanda).ThenBy(t => t.Puesto)
                        .Select(t => new TiradaFila
                        {
                            // Admitido = false: solicitud de alta pendiente de que un coordinador la admita
                            Descripcion = !t.Admitido ? "Solicitud pendiente de admisión" : $"Tanda {t.Tanda}, puesto {t.Puesto}",
                            Puntuacion = !t.Admitido ? "Solicitada" : max is null ? $"{t.Puntuacion}" : $"{t.Puntuacion} / {max}",
                            Pendiente = !t.Admitido
                        })
                        .ToList()
                });
            }

            var nTiradas = tiradas.Count;
            Resumen = Competiciones.Count == 0
                ? string.Empty
                : $"{Competiciones.Count} {(Competiciones.Count == 1 ? "competición" : "competiciones")}, " +
                  $"{nTiradas} {(nTiradas == 1 ? "tirada" : "tiradas")}";
            Mensaje = "Todavía no has participado en ninguna competición.";
            MostrarMensaje = Competiciones.Count == 0;
            System.Diagnostics.Debug.WriteLine($"[MisCompeticiones] {Competiciones.Count} competiciones, {nTiradas} tiradas.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MisCompeticiones] {ex}");
            Mensaje = $"No se han podido cargar las competiciones ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }

    // "FinalRegional" -> "Final regional"
    internal static string Separar(string nombre)
        => Regex.Replace(nombre, "(?<!^)([A-Z])", m => " " + m.Value.ToLowerInvariant());
}