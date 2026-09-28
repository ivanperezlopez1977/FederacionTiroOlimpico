namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Tirada de un deportista en una competición
    /// </summary>
    public class Tirada : ClaseBase
    {
        /// <summary>
        /// Tanda en la que tira el federado
        /// </summary>
        public int Tanda { get; set; }

        /// <summary>
        /// Puesto dentro de la tanda
        /// </summary>
        public int Puesto { get; set; }

        /// <summary>
        /// Puntuación obtenida por el deportista en la tirada
        /// </summary>
        public int Puntuacion { get; set; }

        /// <summary>
        /// Clave foranea de Deportista
        /// </summary>
        public Guid DeportistaId { get; set; }

        /// <summary>
        /// Desportista en la tirada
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