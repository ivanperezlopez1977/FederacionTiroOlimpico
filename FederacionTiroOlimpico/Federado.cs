namespace FederacionTiroOlimpico
{
    /// <summary>
    /// Clase abstracta para el Federado
    /// </summary>
    public abstract class Federado
    {
        public int Id { get; set; }

        /// <summary>
        /// Nombre del federado
        /// </summary>
        public string Nombre { get; set; }

        /// <summary>
        /// Apellidos
        /// </summary>
        public string Apellidos { get; set; }

        /// <summary>
        /// Fecha de alta en la federación
        /// </summary>
        public DateTime FechaAlta { get; set; }

        /// <summary>
        /// Fecha de baja de la federación
        /// </summary>
        public DateTime? FechaBaja { get; set; }

        /// <summary>
        /// Fotografía del federado
        /// </summary>
        public byte[]? Foto { get; set; }
    }
}