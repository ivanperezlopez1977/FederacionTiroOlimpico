using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoConsultasEscritura
{
    public class ArbitroEscritura
    {
        private FederacionTiroOlimpicoContexto contexto = new FederacionTiroOlimpicoContexto();

        /// <summary>
        /// Inserta nuevo árbitro
        /// </summary>
        /// <param name="arbitro">Árbitro de la federación</param>
        public void Inserta(Arbitro arbitro)
        {
            if (arbitro == null)
                throw new ArgumentNullException(nameof(arbitro));

            if (arbitro.Integrante != null)
            {
                arbitro.AltaArbitro = DateTime.Now;

                contexto.ArbitroDB.Add(arbitro);
                contexto.SaveChanges();
            }
            else
            {
                throw new Exception("El árbitro tiene que ser un integrate sde la federación. Integrante no puede ser nulo");
            }
        }

        /// <summary>
        /// Elimina árbitro si no tiene arbitrajes
        /// </summary>
        /// <param name="arbitro">Árbitro de la federación</param>
        public void Elimina(Arbitro arbitro)
        {
            Elimina(arbitro.Id);
        }

        /// <summary>
        /// Elimina árbitro si no tiene arbitrajes
        /// </summary>
        /// <param name="Id"></param>
        public void Elimina(int Id)
        {
            Arbitro arbitro = contexto.ArbitroDB.SingleOrDefault(x => x.Id == Id);

            if (arbitro == null)
                throw new ArgumentNullException(nameof(arbitro));

            if (arbitro != null && !arbitro.Arbitrajes.Any())
            {
                contexto.ArbitroDB.Remove(arbitro);
            }
            else
            {
                throw new Exception("No se ha podido eliminar al árbitro al tener competiciones");
            }
        }

        /// <summary>
        /// Actualiza el contenido del árbitro
        /// </summary>
        /// <param name="arbitro">Árbitro de la federación</param>
        public void Actualiza(Arbitro arbitro)
        {
            Arbitro arbitroOld = contexto.ArbitroDB.SingleOrDefault(x => x == arbitro);
            if (arbitroOld != null)
            {
                arbitroOld = arbitro;
                contexto.SaveChanges();
            }
            else
            {
                throw new Exception("No existe el árbitro para actualizar");
            }
        }
    }
}
