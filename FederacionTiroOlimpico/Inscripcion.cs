using FederacionTiroOlimpico;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Inscripción de un deportista para una tirada
    /// </summary>
    public class Inscripcion
    {
        public int Id { get; set; }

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
        public int DeportistaId { get; set; }

        /// <summary>
        /// Desportista en la inscripción
        /// </summary>
        public Deportista Deportista { get; set; }

        /// <summary>
        /// Clave foranea de la competición
        /// </summary>
        public int CompeticionId { get; set; }

        /// <summary>
        /// Competición en la que se inscribe un deportista
        /// </summary>
        public Competicion Competicion { get; set; }
    }
}