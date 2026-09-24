using System.ComponentModel.DataAnnotations;

namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Deportista de la Federación
    /// </summary>
    public class Deportista
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public enum CategoriaDeportiva { Junior, Senior, Veterano }
        /// <summary>
        /// Categría deportiva del Federado
        /// </summary>
        public CategoriaDeportiva Categoria { get; set; }

        /// <summary>
        /// Inscripciones del deportista en competiciones
        /// </summary>
        public ICollection<Inscripcion>? Inscripciones { get; set; }

        public Guid IntegranteId { get; set; }

        public Integrante? Integrante { get; set; }
    }
}