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
    [RoutePrefix("api/tareas")]
    public class TareasController : BaseApiController
    {
        [HttpGet, Route("")]
        public IHttpActionResult Get(int? proyectoId=null)
        {
            try{return Ok(new GestionRepository().Tareas(null,proyectoId,MiId,EsAdmin));}
            catch(Exception ex){return Manejar(ex);}
        }

        [HttpGet, Route("{id:int}")]
        public IHttpActionResult Get(int id)
        {
            try
            {
                var t=new GestionRepository().Tareas(id,null,MiId,EsAdmin).FirstOrDefault();
                return t==null?(IHttpActionResult)NotFound():Ok(t);
            }
            catch(Exception ex){return Manejar(ex);}
        }

        [JwtAuthorize(Roles = "Administrador")]
        [HttpPost, Route("")]
        public IHttpActionResult Post(TareaEntrada entrada)
        {
            if(entrada==null || !ModelState.IsValid)return BadRequest(ModelState);
            try
            {
                int id=new GestionRepository().CrearTarea(entrada,MiId,EsAdmin);
                return Content(HttpStatusCode.Created,new{Id=id});
            }
            catch(Exception ex){return Manejar(ex);}
        }

        [HttpPut, Route("{id:int}")]
        public IHttpActionResult Put(int id,TareaEntrada entrada)
        {
            if(entrada==null || !ModelState.IsValid)return BadRequest(ModelState);
            try
            {
                bool ok=new GestionRepository().ActualizarTarea(id,entrada,MiId,EsAdmin);
                return ok?(IHttpActionResult)Ok(new{ok=true}):NotFound();
            }
            catch(Exception ex){return Manejar(ex);}
        }

        [JwtAuthorize(Roles = "Administrador")]
        [HttpDelete, Route("{id:int}")]
        public IHttpActionResult Delete(int id)
        {
            try
            {
                bool ok=new GestionRepository().EliminarTarea(id,MiId,EsAdmin);
                return ok?(IHttpActionResult)Ok(new{ok=true}):NotFound();
            }
            catch(Exception ex){return Manejar(ex);}
        }
    }
}
