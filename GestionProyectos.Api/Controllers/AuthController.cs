using GestionProyectos.Api.Data;
using GestionProyectos.Api.Models;
using GestionProyectos.Api.Security;
using System;
using System.Web.Http;

namespace GestionProyectos.Api.Controllers
{
    [RoutePrefix("api/auth")]
    public class AuthController : BaseApiController
    {
        [AllowAnonymous]
        [HttpPost, Route("login")]
        public IHttpActionResult Login(LoginSolicitud entrada)
        {
            if (entrada == null || !ModelState.IsValid) return BadRequest("Ingrese correo y contraseña válidos.");
            try
            {
                var u = new GestionRepository().Login(entrada.Email, entrada.Password);
                if (u == null) return Unauthorized();
                var token = JwtSecurity.Emitir(u);
                return Ok(new { Token = token, Usuario = u, ExpiraEnMinutos = 120 });
            }
            catch (Exception ex) { return Manejar(ex); }
        }

        [JwtAuthorize]
        [HttpGet, Route("yo")]
        public IHttpActionResult Yo()
        {
            return Ok(new
            {
                Id = MiId,
                Nombre = UsuarioActual.Identity.Name,
                Rol = EsAdmin ? "Administrador" : "Usuario"
            });
        }
    }
}
