using System.ComponentModel.DataAnnotations;

namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Modalidad de la conpetición
    /// </summary>
    public class Modalidad : ClaseBase
    {
        /// <summary>
        /// Nombre de la modalidad
        /// </summary>
        [Required(ErrorMessage = "El nombre de la modalidad es obligatorio")]
        public string Nombre { get; set; }

        /// <summary>
        /// Descripción de la modalidad
        /// </summary>
        public string? Descripcion { get; set; }

        /// <summary>
        /// Observaciones
        /// </summary>
        public string? Observaciones { get; set; }

        /// <summary>
        /// Número de series
        /// </summary>
        public int? NumeroSeries { get; set; }

        /// <summary>
        /// Tipo de arma usada
        /// </summary>
        public string? TipoArma { get; set; }

        /// <summary>
        /// Número de disparos por serie
        /// </summary>
        public int? DisparosSerie { get; set; }

        /// <summary>
        /// Puntuación máxima
        /// </summary>
        public int? PuntuacionMaxima { get; set; }

        /// <summary>
        /// True si es una disciplina olímpica
        /// </summary>
        public bool? Olimpica { get; set; }
    }
}