using FederacionTiroOlimpico;

namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Árbitro de competiciones
    /// </summary>
    public class Arbitro : Federado
    {
        /// <summary>
        /// Fecha de alta como árbitro
        /// </summary>
        public DateTime AltaArbitro { get; set; }

        /// <summary>
        /// True si es árbitro internacional
        /// </summary>
        public bool Internacional { get; set; }

        /// <summary>
        /// Lista con arbitrajes
        /// </summary>
        public ICollection<Arbitraje> Arbitrajes { get; set; }
    }
}
