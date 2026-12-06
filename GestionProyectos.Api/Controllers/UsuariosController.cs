using System;
using System.Linq;
using System.Net;
using System.Web.Http;
using GestionProyectos.Api.Data;
using GestionProyectos.Api.Models;
using GestionProyectos.Api.Security;

namespace GestionProyectos.Api.Controllers
{
    [JwtAuthorize]
    [RoutePrefix("api/usuarios")]
    public class UsuariosController : BaseApiController
    {
        [HttpGet, Route("")]
        public IHttpActionResult Get()
        {
            if (!EsAdmin) return StatusCode(HttpStatusCode.Forbidden);
            try { return Ok(new GestionRepository().Usuarios()); }
            catch (Exception ex) { return Manejar(ex); }
        }

        [HttpGet, Route("{id:int}")]
        public IHttpActionResult Get(int id)
        {
            if (!EsAdmin && MiId != id) return StatusCode(HttpStatusCode.Forbidden);
            try
            {
                var u = new GestionRepository().Usuarios(id).FirstOrDefault();
                return u==null ? (IHttpActionResult)NotFound() : Ok(u);
            }
            catch (Exception ex) { return Manejar(ex); }
        }

        [JwtAuthorize(Roles="Administrador")]
        [HttpPost, Route("")]
        public IHttpActionResult Post(UsuarioEntrada entrada)
        {
            if (entrada==null || !ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                int id=new GestionRepository().CrearUsuario(entrada);
                return Content(HttpStatusCode.Created,new { Id=id });
            }
            catch(Exception ex){return Manejar(ex);}
        }

        [JwtAuthorize(Roles="Administrador")]
        [HttpPut, Route("{id:int}")]
        public IHttpActionResult Put(int id,UsuarioEntrada entrada)
        {
            if(entrada==null || !ModelState.IsValid)return BadRequest(ModelState);
            if(id==MiId && !entrada.Activo)return BadRequest("No puede desactivar su propia cuenta.");
            try
            {
                bool cambiado=new GestionRepository().ActualizarUsuario(id,entrada);
                return cambiado?(IHttpActionResult)Ok(new{ok=true}):NotFound();
            }
            catch(Exception ex){return Manejar(ex);}
        }

        [JwtAuthorize(Roles="Administrador")]
        [HttpDelete, Route("{id:int}")]
        public IHttpActionResult Delete(int id)
        {
            if(id==MiId)return BadRequest("No puede desactivar su propia cuenta.");
            try
            {
                bool cambiado=new GestionRepository().DesactivarUsuario(id);
                return cambiado?(IHttpActionResult)Ok(new{ok=true}):NotFound();
            }
            catch(Exception ex){return Manejar(ex);}
        }
    }
}
