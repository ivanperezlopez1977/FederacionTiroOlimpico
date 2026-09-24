using System.ComponentModel.DataAnnotations;

namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Competición que se celebra en la federación
    /// </summary>
    public class Competicion
    {
        private DateTime fechaLimite;
        private DateTime fecha;

        public Competicion() => Tipo = TipoCompeticiones.Preparatoria;

        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Fecha de la competición
        /// </summary>
        public DateTime Fecha
        {
            get => fecha;
            set
            {
                fecha = fechaLimite = value;
                fechaLimite = fechaLimite.AddDays(-2);
            }
        }

        /// <summary>
        /// Fecha límite de la inscripción
        /// </summary>
        public DateTime FechaLimite { get => fechaLimite; set => fechaLimite = value; }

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

        /// <summary>
        /// Lista con arbitrajes
        /// </summary>
        public ICollection<Arbitraje>? Arbitrajes { get; set; }

        /// <summary>
        /// Inscripciones en la competición
        /// </summary>
        public ICollection<Inscripcion>? Inscripciones { get; set; }
    }
}