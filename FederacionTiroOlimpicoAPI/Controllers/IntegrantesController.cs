using FederacionTiroOlimpicoConsultasEscritura;
using FederacionTiroOlimpicoConsultasLectura;
using FederacionTiroOlimpicoModelo;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace FederacionTiroOlimpicoAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class IntegrantesController : ControllerBase
    {
        // GET: api/<IntegrantesController>
        [HttpGet]
        public IEnumerable<Integrante> Get()
        {
            //HttpContext.Response.Headers.Add("Content-Type", "application/json");
            HttpContext.Response.Headers.Add("Access-Control-Allow-Origin", "*");
            //HttpContext.Response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS, PUT, DELETE");

            return new IntegrantesLectura().listaIntegrantes(); ;
        }

        // GET api/<IntegrantesController>/5
        [HttpGet("{id}")]
        public Integrante Get(int id)
        {
            HttpContext.Response.Headers.Add("Access-Control-Allow-Origin", "*");
            return new IntegrantesLectura().listaIntegrantes(id);
        }

        // POST api/<IntegrantesController>
        [HttpPost]
        public void Post([FromBody] Integrante value)
        {
            if (value == null)
            {
                BadRequest();
            }

            new IntegranteEscritura().Inserta(value);

            Ok(value);
        }

        // PUT api/<IntegrantesController>/5
        [HttpPut("{id}")]
        public void Put(int id, [FromBody] Integrante value)
        {
            if (value == null)
            {
                BadRequest();
            }

            new IntegranteEscritura().Actualiza(value);

            Ok(value);
        }

        // DELETE api/<IntegrantesController>/5
        [HttpDelete("{id}")]
        public void Delete(int id)
        {
            new IntegranteEscritura().Elimina(Get(id));

            Ok();
        }
    }
}
