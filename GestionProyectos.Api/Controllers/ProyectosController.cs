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
    [RoutePrefix("api/proyectos")]
    public class ProyectosController : BaseApiController
    {
        [HttpGet, Route("")]
        public IHttpActionResult Get()
        {
            try { return Ok(new GestionRepository().Proyectos(null,MiId,EsAdmin)); }
            catch(Exception ex) { return Manejar(ex); }
        }

        [HttpGet, Route("{id:int}")]
        public IHttpActionResult Get(int id)
        {
            try
            {
                var p = new GestionRepository().Proyectos(id,MiId,EsAdmin).FirstOrDefault();
                return p==null?(IHttpActionResult)NotFound():Ok(p);
            }
            catch(Exception ex){return Manejar(ex);}
        }

        [JwtAuthorize(Roles="Administrador")]
        [HttpPost, Route("")]
        public IHttpActionResult Post(ProyectoEntrada entrada)
        {
            if(entrada==null || !ModelState.IsValid)return BadRequest(ModelState);
            try
            {
                int id=new GestionRepository().CrearProyecto(entrada);
                return Content(HttpStatusCode.Created,new{Id=id});
            }
            catch(Exception ex){return Manejar(ex);}
        }

        [JwtAuthorize(Roles="Administrador")]
        [HttpPut, Route("{id:int}")]
        public IHttpActionResult Put(int id,ProyectoEntrada entrada)
        {
            if(entrada==null || !ModelState.IsValid)return BadRequest(ModelState);
            try
            {
                bool ok=new GestionRepository().ActualizarProyecto(id,entrada);
                return ok?(IHttpActionResult)Ok(new{ok=true}):NotFound();
            }
            catch(Exception ex){return Manejar(ex);}
        }

        [JwtAuthorize(Roles="Administrador")]
        [HttpDelete, Route("{id:int}")]
        public IHttpActionResult Delete(int id)
        {
            try
            {
                bool ok=new GestionRepository().CerrarProyecto(id);
                return ok?(IHttpActionResult)Ok(new{ok=true,mensaje="Proyecto cerrado"}):NotFound();
            }
            catch(Exception ex){return Manejar(ex);}
        }

        [HttpGet, Route("{id:int}/tareas")]
        public IHttpActionResult Tareas(int id)
        {
            try
            {
                var repo=new GestionRepository();
                if(!repo.Proyectos(id,MiId,EsAdmin).Any())return NotFound();
                return Ok(repo.Tareas(null,id,MiId,EsAdmin));
            }
            catch(Exception ex){return Manejar(ex);}
        }
    }
}
