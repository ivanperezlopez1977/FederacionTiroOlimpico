using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using FederacionTiroOlimpicoMaui.Services;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoMaui.ViewModels;

public class CompeticionFila
{
    public string Titulo { get; init; } = string.Empty;         // modalidad
    public string Detalle { get; init; } = string.Empty;        // "12 may 2026, Final regional"
    public string Estado { get; init; } = string.Empty;         // Abierta / Cerrada / Finalizada
    public string Arbitro { get; init; } = string.Empty;        // "Árbitro: Nombre Apellidos"
    public string Participantes { get; init; } = string.Empty;  // "12 deportistas admitidos"
    public string Observaciones { get; init; } = string.Empty;  // vacío si no hay
}

public partial class CompeticionesViewModel : ObservableObject
{
    private static readonly CultureInfo Es = new("es-ES");

    private readonly IListadoCompeticionesService _servicio;

    [ObservableProperty] private string resumen = string.Empty;
    [ObservableProperty] private string mensaje = "Cargando...";
    [ObservableProperty] private bool mostrarMensaje = true;
    [ObservableProperty] private bool ocupado;

    public ObservableCollection<CompeticionFila> Competiciones { get; } = new();

    public CompeticionesViewModel(IListadoCompeticionesService servicio)
    {
        _servicio = servicio;
    }

    // Se llama desde OnAppearing
    public async Task CargarAsync()
    {
        Competiciones.Clear();
        MostrarMensaje = true;

        try
        {
            Ocupado = true;
            Mensaje = "Cargando...";

            var lista = await _servicio.ObtenerAsync();

            foreach (var r in lista)
            {
                var c = r.Competicion;
                var arbitro = c.Arbitro?.Integrante;

                Competiciones.Add(new CompeticionFila
                {
                    Titulo = c.Modalidad?.Nombre ?? "Competición",
                    Detalle = $"{c.FechaCompeticion.ToString("d MMM yyyy", Es)}, {MisCompeticionesViewModel.Separar(c.Tipo.ToString())}",
                    Estado = c.Estado.ToString(),
                    Arbitro = arbitro is null ? "Sin árbitro asignado" : $"Árbitro: {arbitro.Nombre} {arbitro.Apellidos}",
                    Participantes = r.Participantes switch
                    {
                        0 => "Todavía sin deportistas admitidos",
                        1 => "1 deportista admitido",
                        var n => $"{n} deportistas admitidos"
                    },
                    Observaciones = c.Observaciones ?? string.Empty
                });
            }

            var abiertas = lista.Count(r => r.Competicion.Estado == Competicion.EstadoCompeticiones.Abierta);
            Resumen = lista.Count == 0
                ? string.Empty
                : $"{lista.Count} {(lista.Count == 1 ? "competición" : "competiciones")}, {abiertas} {(abiertas == 1 ? "abierta" : "abiertas")}";

            Mensaje = "Todavía no hay competiciones.";
            MostrarMensaje = Competiciones.Count == 0;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Competiciones] {ex}");
            Mensaje = $"No se han podido cargar las competiciones ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }
}
