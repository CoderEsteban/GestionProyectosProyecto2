using System;
using System.Data.SqlClient;
using System.Net;
using System.Security.Claims;
using System.Web.Http;
using GestionProyectos.Api.Security;

namespace GestionProyectos.Api.Controllers
{
    public abstract class BaseApiController : ApiController
    {
        protected ClaimsPrincipal UsuarioActual
        {
            get { return User as ClaimsPrincipal; }
        }

        protected int MiId
        {
            get { return JwtSecurity.Id(UsuarioActual); }
        }

        protected bool EsAdmin
        {
            get { return UsuarioActual != null && UsuarioActual.IsInRole("Administrador"); }
        }

        protected IHttpActionResult Manejar(Exception ex)
        {
            if (ex is UnauthorizedAccessException) return StatusCode(HttpStatusCode.Forbidden);
            if (ex is ArgumentException) return BadRequest(ex.Message);
            var sql = ex as SqlException;
            if (sql != null && (sql.Number == 2601 || sql.Number == 2627))
                return BadRequest("Ya existe un registro con ese valor único.");
            if (sql != null && sql.Number == 547)
                return BadRequest("La operación viola una relación entre tablas.");
            return InternalServerError();
        }
    }
}
