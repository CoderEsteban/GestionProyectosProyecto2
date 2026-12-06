using System;
using System.Web.Http;
using GestionProyectos.Api.Data;
using GestionProyectos.Api.Security;

namespace GestionProyectos.Api.Controllers
{
    [JwtAuthorize]
    [RoutePrefix("api/catalogos")]
    public class CatalogosController : BaseApiController
    {
        [HttpGet, Route("{tipo}")]
        public IHttpActionResult Get(string tipo)
        {
            try { return Ok(new GestionRepository().Catalogo(tipo.ToLowerInvariant())); }
            catch(Exception ex) { return Manejar(ex); }
        }
    }
}
