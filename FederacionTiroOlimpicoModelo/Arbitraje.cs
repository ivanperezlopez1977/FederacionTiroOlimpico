namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Relación de árbitros por competición
    /// </summary>
    public class Arbitraje
    {
        /// <summary>
        /// Clave foranea de árbitro
        /// </summary>
        public int ArbitroId { get; set; }

        /// <summary>
        /// Árbitro en la competición
        /// </summary>
        public Arbitro Arbitro { get; set; }

        /// <summary>
        /// Clave foranea de la competición
        /// </summary>
        public int CompeticionId { get; set; }

        /// <summary>
        /// Competición con árbitro
        /// </summary>
        public Competicion? Competicion { get; set; }
    }
}
