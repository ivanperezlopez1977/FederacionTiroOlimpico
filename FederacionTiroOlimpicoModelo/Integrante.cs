namespace FederacionTiroOlimpicoModelo
{
    /// <summary>
    /// Socio integrante de la Federación
    /// </summary>
    public class Integrante : ClaseBase
    {
        /// <summary>
        /// Nombre del federado
        /// </summary>
        public string Nombre { get; set; }

        /// <summary>
        /// Apellidos del federado
        /// </summary>
        public string Apellidos { get; set; }

        public enum Perfil { Deportista, Director, Coordinador, Administrador }
        /// <summary>
        /// Perfil del usuario en la aplicación
        /// </summary>
        public Perfil PerfilUsuario { get; set; }

        /// <summary>
        /// Usuario para el acceso a la aplicación
        /// </summary>
        public string Usuario { get; set; }

        /// <summary>
        /// Contraseña del federado (almacenada como hash)
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        /// Fecha de nacimiento del federado
        /// </summary>
        public DateTime FechaNacimiento { get; set; }

        /// <summary>
        /// Dirección del federado
        /// </summary>
        public string? Direccion { get; set; }

        /// <summary>
        /// Teléfono del federado
        /// </summary>
        public string? Telefono { get; set; }

        /// <summary>
        /// Fecha de alta en la federación
        /// </summary>
        public DateTime FechaAlta { get; set; }

        /// <summary>
        /// Fecha de baja de la federación. Necesaria para la baja física o lógica del federado
        /// </summary>
        public DateTime? FechaBaja { get; set; }

        /// <summary>
        /// Fotografía del federado
        /// </summary>
        public byte[]? Foto { get; set; }

        /// <summary>
        /// Correo electrónico del federado
        /// </summary>
        public string? Email { get; set; }

        public Deportista? Deportista { get; set; }

        public Arbitro? Arbitro { get; set; }

        /// <summary>
        /// Establece la contraseña generando su hash
        /// </summary>
        public void EstablecerPassword(string password)
        {
            Password = BCrypt.Net.BCrypt.HashPassword(password);
        }

        /// <summary>
        /// Verifica si la contraseña introducida es correcta
        /// </summary>
        public bool VerificarPassword(string password)
        {
            return BCrypt.Net.BCrypt.Verify(password, Password);
        }
    }
}