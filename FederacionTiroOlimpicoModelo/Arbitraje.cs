using System.ComponentModel.DataAnnotations;

namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Relación de árbitros por competición
    /// </summary>
    public class Arbitraje
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Clave foranea de árbitro
        /// </summary>
        public Guid ArbitroId { get; set; }

        /// <summary>
        /// Árbitro en la competición
        /// </summary>
        public Arbitro Arbitro { get; set; }

        /// <summary>
        /// Clave foranea de la competición
        /// </summary>
        public Guid CompeticionId { get; set; }

        /// <summary>
        /// Competición con árbitro
        /// </summary>
        public Competicion? Competicion { get; set; }
    }
}
