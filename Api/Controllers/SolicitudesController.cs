using Api.Models;
using Api.Repositories;
using System;
using System.Web;
using System.Web.Http;

namespace Api.Controllers
{
    [RoutePrefix("api/solicitudes")]
    public class SolicitudesController : ApiController
    {
        // GET api/solicitudes
        [HttpGet, Route("")]
        public IHttpActionResult ObtenerTodas()
        {
            var solicitudes = SolicitudSoporteRepository.ObtenerTodas();
            return Ok(solicitudes);
        }

        // GET api/solicitudes/{id}
        [HttpGet, Route("{id:int}", Name = "ObtenerSolicitudPorId")]
        public IHttpActionResult ObtenerPorId(int id)
        {
            var solicitud = SolicitudSoporteRepository.ObtenerPorId(id);
            if (solicitud == null) return NotFound();
            return Ok(solicitud);
        }

        // POST api/solicitudes
        [HttpPost, Route("")]
        public IHttpActionResult Crear([FromBody] SolicitudSoporte solicitud)
        {
            if (solicitud == null)
                return BadRequest("No se recibieron datos.");

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Inyectar UsuarioId desde la sesión web
            var session = HttpContext.Current?.Session;
            if (session?["UsuarioId"] != null)
                solicitud.UsuarioId = (int)session["UsuarioId"];
            else
                solicitud.UsuarioId = 1; // fallback al primer usuario si no hay sesión

            var creada = SolicitudSoporteRepository.Agregar(solicitud);
            return CreatedAtRoute("ObtenerSolicitudPorId",
                new { id = creada.Id }, creada);
        }

        // PUT api/solicitudes/{id}/estado
        [HttpPut, Route("{id:int}/estado")]
        public IHttpActionResult ActualizarEstado(int id,
            [FromBody] ActualizarEstadoRequest request)
        {
            if (request == null)
                return BadRequest("No se recibió el estado.");

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            bool ok = SolicitudSoporteRepository.ActualizarEstado(id, request.Estado);
            if (!ok) return NotFound();

            return Ok(new { mensaje = "Estado actualizado correctamente.", id, estado = request.Estado });
        }

        // DELETE api/solicitudes/{id}
        [HttpDelete, Route("{id:int}")]
        public IHttpActionResult Eliminar(int id)
        {
            bool ok = SolicitudSoporteRepository.Eliminar(id);
            if (!ok) return NotFound();
            return Ok(new { mensaje = "Solicitud eliminada correctamente.", id });
        }
    }
}
