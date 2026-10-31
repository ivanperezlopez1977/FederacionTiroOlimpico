namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Tirada de un deportista en una competición.
    /// Es la inscripción de un deportista en una competición, con su puntuación obtenida y su posición en la tanda.
    /// </summary>
    public class Tirada : ClaseBase
    {
        /// <summary>
        /// Tanda en la que tira el federado (1º, 2º, 3º, ...)
        /// </summary>
        public int Tanda { get; set; }

        /// <summary>
        /// Puesto dentro de la tanda (1 al 40 según galería)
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

        /// <summary>
        /// True si está admitido el deportista
        /// </summary>
        public bool Admitido { get; set; }
    }
}