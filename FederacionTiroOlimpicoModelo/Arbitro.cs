using System.ComponentModel.DataAnnotations;

namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Árbitro de competiciones
    /// </summary>
    public class Arbitro
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Fecha de alta como árbitro
        /// </summary>
        public DateTime AltaArbitro { get; set; }

        /// <summary>
        /// True si es árbitro internacional
        /// </summary>
        public bool Internacional { get; set; }

        /// <summary>
        /// Clave foránea de Integrante
        /// </summary>
        public Guid IntegranteId { get; set; }

        /// <summary>
        /// Integrante de la federacíón
        /// </summary>
        public Integrante? Integrante { get; set; }

        /// <summary>
        /// Lista con arbitrajes
        /// </summary>
        public ICollection<Arbitraje>? Arbitrajes { get; set; }
    }
}
