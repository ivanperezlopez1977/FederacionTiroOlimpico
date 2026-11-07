namespace FederacionTiroOlimpicoMaui.Services;

// Datos editables de un árbitro (el integrante no se cambia una vez creado)
public record DatosArbitro(
    DateTime AltaArbitro,
    string? LicenciaNacional,
    string? LicenciaInternacional);

// Una fila del listado
public record ArbitroResumen(
    Guid Id,
    string Nombre,
    string Apellidos,
    string Usuario,
    DateTime AltaArbitro,
    string? LicenciaNacional,
    string? LicenciaInternacional,
    DateTime? FechaBajaIntegrante,
    int Competiciones);

// Integrante que todavía puede ser nombrado árbitro
public record CandidatoArbitro(Guid IntegranteId, string Nombre, string Apellidos, string Usuario);

public record ResultadoArbitro(bool Correcto, string Mensaje);

public interface IGestionArbitrosService
{
    // Busca por nombre, apellidos, usuario o licencia (todas las palabras deben aparecer).
    Task<IReadOnlyList<ArbitroResumen>> BuscarAsync(string texto);

    Task<DatosArbitro?> ObtenerAsync(Guid arbitroId);

    // Integrantes activos que aún no son árbitros.
    Task<IReadOnlyList<CandidatoArbitro>> ObtenerCandidatosAsync();

    Task<ResultadoArbitro> CrearAsync(Guid integranteId, DatosArbitro datos);

    Task<ResultadoArbitro> ActualizarAsync(Guid arbitroId, DatosArbitro datos);

    // Quita la condición de árbitro (el integrante se conserva).
    // Si es responsable de alguna competición no se permite.
    Task<ResultadoArbitro> EliminarAsync(Guid arbitroId);
}
