using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoConsultasEscritura
{
    public class IntegranteEscritura
    {
        private FederacionTiroOlimpicoContexto contexto = new FederacionTiroOlimpicoContexto();

        /// <summary>
        /// Inserta un nuevo socio federado
        /// </summary>
        /// <param name="integrante">Integrante de la federación</param>
        public void Inserta(Integrante integrante)
        {
            contexto.IntegranteDB.Add(integrante);
            contexto.SaveChanges();
        }

        /// <summary>
        /// Elimina un integrante de la federación
        /// </summary>
        /// <param name="integrante">Integrante de la federación</param>
        public void Elimina(Integrante integrante)
        {
            Integrante? integranteOld = contexto.IntegranteDB.SingleOrDefault(x => x.Id == integrante.Id);
            if (integranteOld != null)
            {
                integranteOld.FechaBaja = DateTime.Now;
                contexto.SaveChanges();
            }
        }

        /// <summary>
        /// Actualiza los datos de un integrante de la federación
        /// </summary>
        /// <param name="integrante">Integrante de la federación</param>
        public void Actualiza(Integrante integrante)
        {
            Integrante? integranteOld = contexto.IntegranteDB.SingleOrDefault(x => x.Id == integrante.Id);

            if (integranteOld != null)
            {
                integranteOld = integrante;
                contexto.SaveChanges();
            }
        }
    }
}