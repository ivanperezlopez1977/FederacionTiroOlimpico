using System.ComponentModel.DataAnnotations;

namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Modalidad de la conpetición
    /// </summary>
    public class Modalidad
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Nombre de la modalidad
        /// </summary>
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
        public int? Series { get; set; }

        /// <summary>
        /// Tipo de arma usada
        /// </summary>
        public string TipoArma { get; set; }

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