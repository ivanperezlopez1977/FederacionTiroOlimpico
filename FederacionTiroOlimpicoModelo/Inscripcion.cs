using System.ComponentModel.DataAnnotations;

namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Inscripción de un deportista para una tirada
    /// </summary>
    public class Inscripcion
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Fecha de la inscripción
        /// </summary>
        public DateTime Fecha { get; set; }

        /// <summary>
        /// Tanda en la que tira el federado
        /// </summary>
        public int Tanda { get; set; }

        /// <summary>
        /// Puesto dentro de la tanda
        /// </summary>
        public int Puesto { get; set; }

        /// <summary>
        /// Clave foranea de Deportista
        /// </summary>
        public Guid DeportistaId { get; set; }

        /// <summary>
        /// Desportista en la inscripción
        /// </summary>
        public Deportista? Deportista { get; set; }

        /// <summary>
        /// Clave foranea de la competición
        /// </summary>
        public Guid CompeticionId { get; set; }

        /// <summary>
        /// Competición en la que se inscribe un deportista
        /// </summary>
        public Competicion? Competicion { get; set; }
    }
}