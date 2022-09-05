using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoConsultasLectura
{
    public class IntegrantesLectura
    {
        FederacionTiroOlimpicoContexto contexto = new FederacionTiroOlimpicoContexto();

        /// <summary>
        /// Lista con todos los integrantes
        /// </summary>
        /// <returns>Lista de integrantes de la federación</returns>
        public IEnumerable<Integrante>? listaIntegrantes() 
        {
            return contexto.IntegranteDB.ToList().AsEnumerable(); 
        }

        /// <summary>
        /// Lista con todos los integrantes
        /// </summary>
        /// <returns>Lista de integrantes de la federación</returns>
        public Integrante? listaIntegrantes(int id)
        {
            return contexto.IntegranteDB.FirstOrDefault(x=>x.Id==id);
        }
    }
}