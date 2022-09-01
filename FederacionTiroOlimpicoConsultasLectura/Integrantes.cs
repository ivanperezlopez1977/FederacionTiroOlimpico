using FederacionTiroOlimpicoEntity;
using FederacionTiroOlimpicoModelo;

namespace FederacionTiroOlimpicoConsultasLectura
{
    public class IntegrantesLista
    {
        FederacionTiroOlimpicoContexto contexto = new FederacionTiroOlimpicoContexto();

        /// <summary>
        /// Lista con todos los integrantes
        /// </summary>
        /// <returns>Lista de integrantes de la federación</returns>
        public List<Integrante>? listaIntegrantes() 
        {
            return contexto.IntegranteDB.ToList(); 
        }
    }
}