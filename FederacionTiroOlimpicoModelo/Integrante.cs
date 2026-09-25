using System.ComponentModel.DataAnnotations;

namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Socio integrante de la Federación
    /// </summary>
    public class Integrante
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Nombre del federado
        /// </summary>
        public string Nombre { get; set; }

        /// <summary>
        /// Apellidos
        /// </summary>
        public string Apellidos { get; set; }

        /// <summary>
        /// Fecha de nacimiento del federado
        /// </summary>
        public DateTime FechaNacimiento { get; set; }

        /// <summary>
        /// Dirección del federado
        /// </summary>
        public string Direccion { get; set; }

        /// <summary>
        /// Teléfono del federado
        /// </summary>
        public string Telefono { get; set; }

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

        /// <summary>
        /// Correo electrónico del socio federado
        /// </summary>
        public string? Email { get; set; }

        public Deportista? Deportista { get; set; }

        public Arbitro? Arbitro { get; set; }
    }
}