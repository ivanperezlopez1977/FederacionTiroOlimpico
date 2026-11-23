namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Competición que se celebra en la federación
    /// </summary>
    public class Competicion : ClaseBase
    {

        public Competicion() => Tipo = TipoCompeticiones.Preparatoria;

        /// <summary>
        /// Fecha de ejecución de la competición
        /// </summary>
        public DateTime FechaCompeticion { get; set; }

        public const int DiasAntelacionInscripcion = 7;

        // Se calcula al leerla: EF Core no pasa por los setters al cargar de la base de datos
        public DateTime FechaLimite => FechaCompeticion.AddDays(-DiasAntelacionInscripcion);

        public string? Observaciones { get; set; }

        public enum TipoCompeticiones { Preparatoria, FinalRegional, FinalNacional, Complementaria, Open, InterClubs }
        /// <summary>
        /// Tipo de competición
        /// </summary>
        public TipoCompeticiones Tipo { get; set; }

        /// <summary>
        /// Clave foránea de la modalidad
        /// </summary>
        public Guid ModalidadId { get; set; }

        /// <summary>
        /// Modalidad de tiro
        /// </summary>
        public Modalidad? Modalidad { get; set; }

        public enum EstadoCompeticiones { Abierta, Cerrada, Finalizada }
        /// <summary>
        /// Estado de la competición
        /// </summary>
        public EstadoCompeticiones Estado { get; set; }

        /// <summary>
        /// Arbitro responsable de la competición
        /// </summary>
        public Arbitro? Arbitro { get; set; }

        /// <summary>
        /// Tiradas en la competición
        /// </summary>
        public ICollection<Tirada>? Tiradas { get; set; }
    }
}