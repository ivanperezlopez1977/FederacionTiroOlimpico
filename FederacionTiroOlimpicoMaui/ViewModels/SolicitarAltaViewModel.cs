using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FederacionTiroOlimpicoMaui.Services;

namespace FederacionTiroOlimpicoMaui.ViewModels;

// Una competición en la que el deportista puede solicitar el alta
public class CompeticionDisponible
{
    public Guid Id { get; init; }
    public string Titulo { get; init; } = string.Empty;         // nombre de la modalidad
    public string Detalle { get; init; } = string.Empty;        // "12 may 2026, Final regional"
    public string Observaciones { get; init; } = string.Empty;  // vacío si no hay

    // Comando del ViewModel, que cada tarjeta lleva consigo: así el botón no tiene que
    // buscar el ViewModel subiendo por el árbol visual (RelativeSource), que falla con enlaces compilados.
    public System.Windows.Input.ICommand? Solicitar { get; init; }
}

public partial class SolicitarAltaViewModel : ObservableObject
{
    private static readonly CultureInfo Es = new("es-ES");

    private readonly ISolicitudAltaService _servicio;
    private readonly AuthState _authState;

    [ObservableProperty] private string resumen = string.Empty;
    [ObservableProperty] private string mensaje = "Cargando...";
    [ObservableProperty] private string mensajeError = string.Empty;
    [ObservableProperty] private string mensajeOk = string.Empty;
    [ObservableProperty] private bool ocupado;
    [ObservableProperty] private bool mostrarMensaje = true;

    public ObservableCollection<CompeticionDisponible> Disponibles { get; } = new();

    public SolicitarAltaViewModel(ISolicitudAltaService servicio, AuthState authState)
    {
        _servicio = servicio;
        _authState = authState;
    }

    // Se llama desde OnAppearing
    public async Task CargarAsync()
    {
        Disponibles.Clear();
        MensajeError = MensajeOk = string.Empty;
        MostrarMensaje = true;

        var integrante = _authState.IntegranteActual;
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

            var competiciones = await _servicio.ObtenerDisponiblesAsync(integrante.Id);

            if (competiciones is null)
            {
                Resumen = string.Empty;
                Mensaje = "Tu usuario no tiene ficha de deportista, así que no puedes solicitar el alta en competiciones.";
                return;
            }

            foreach (var c in competiciones)
            {
                Disponibles.Add(new CompeticionDisponible
                {
                    Id = c.Id,
                    Titulo = c.Modalidad?.Nombre ?? "Competición",
                    Detalle = $"{c.FechaCompeticion.ToString("d MMM yyyy", Es)}, {MisCompeticionesViewModel.Separar(c.Tipo.ToString())}",
                    Observaciones = c.Observaciones ?? string.Empty,
                    Solicitar = SolicitarCommand
                });
            }

            ActualizarResumen();
            System.Diagnostics.Debug.WriteLine($"[SolicitarAlta] {Disponibles.Count} competiciones disponibles.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SolicitarAlta] {ex}");
            Mensaje = $"No se han podido cargar las competiciones ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }

    private void ActualizarResumen()
    {
        var n = Disponibles.Count;
        Resumen = n == 0 ? string.Empty : $"{n} {(n == 1 ? "competición abierta" : "competiciones abiertas")}";
        Mensaje = "No hay competiciones abiertas a las que puedas solicitar el alta.";
        MostrarMensaje = n == 0;
    }

    [RelayCommand]
    private async Task SolicitarAsync(CompeticionDisponible? competicion)
    {
        if (competicion is null || Ocupado) return;

        var integrante = _authState.IntegranteActual;
        if (integrante is null) return;

        MensajeError = MensajeOk = string.Empty;

        var confirmado = await Shell.Current.DisplayAlert(
            "Solicitar alta",
            $"¿Quieres solicitar el alta en {competicion.Titulo} ({competicion.Detalle})?",
            "Solicitar", "Cancelar");
        if (!confirmado) return;

        try
        {
            Ocupado = true;
            var resultado = await _servicio.SolicitarAsync(integrante.Id, competicion.Id);

            if (resultado.Correcto)
            {
                Disponibles.Remove(competicion);   // ya no está disponible
                ActualizarResumen();
                MensajeOk = resultado.Mensaje;
            }
            else
            {
                MensajeError = resultado.Mensaje;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SolicitarAlta] {ex}");
            MensajeError = $"No se ha podido enviar la solicitud ({ex.GetType().Name}: {ex.Message})";
        }
        finally
        {
            Ocupado = false;
        }
    }
}
