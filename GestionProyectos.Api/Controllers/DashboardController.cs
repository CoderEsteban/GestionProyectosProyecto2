using System;
using System.Web.Http;
using GestionProyectos.Api.Data;
using GestionProyectos.Api.Security;

namespace GestionProyectos.Api.Controllers
{
    [JwtAuthorize]
    [RoutePrefix("api/dashboard")]
    public class DashboardController : BaseApiController
    {
        [HttpGet, Route("indicadores")]
        public IHttpActionResult Indicadores()
        {
            try { return Ok(new GestionRepository().Indicadores(MiId,EsAdmin)); }
            catch(Exception ex){return Manejar(ex);}
        }
    }
}
