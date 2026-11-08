namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Competición que se celebra en la federación
    /// </summary>
    public class Competicion : ClaseBase
    {
        private DateTime fechaLimite;
        private DateTime fechaCompeticion;

        public Competicion() => Tipo = TipoCompeticiones.Preparatoria;

        /// <summary>
        /// Fecha de la competición
        /// </summary>
        public DateTime FechaCompeticion
        {
            get => fechaCompeticion;
            set
            {
                fechaCompeticion = fechaLimite = value;
                fechaLimite = fechaLimite.AddDays(-7);
            }
        }

        /// <summary>
        /// Fecha límite de la inscripción
        /// </summary>
        public DateTime FechaLimite { get => fechaLimite; }

        /// <summary>
        /// Observaciones de la competición
        /// </summary>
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