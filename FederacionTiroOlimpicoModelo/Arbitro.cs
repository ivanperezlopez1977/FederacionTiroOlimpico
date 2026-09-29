namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Árbitro de competiciones
    /// </summary>
    public class Arbitro : ClaseBase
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
        /// Licencia del federado como árbitro nacional
        /// </summary>
        public string? LicenciaFederativaNacional { get; set; }

        /// <summary>
        /// Licencia del federado como árbitro internacional
        /// </summary>
        public string? LicenciaFederativaInternacional { get; set; }

        /// <summary>
        /// Clave foránea de Integrante
        /// </summary>
        public Guid IntegranteId { get; set; }

        /// <summary>
        /// Integrante de la federacíón
        /// </summary>
        public Integrante? Integrante { get; set; }
    }
}
