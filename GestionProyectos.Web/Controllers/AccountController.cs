using System.Web.Mvc;
using GestionProyectos.Web.Models;
using GestionProyectos.Web.Services;

namespace GestionProyectos.Web.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        public ActionResult Login()
        {
            if (Session["Token"] != null) return RedirectToAction("Index", "Dashboard");
            return View(new LoginFormulario());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Login(LoginFormulario modelo)
        {
            if (!ModelState.IsValid) return View(modelo);
            var resultado = new ApiCliente().Solicitar<LoginRespuesta>("POST", "api/auth/login",
                new { Email = modelo.Email, Password = modelo.Password });
            if (!resultado.Ok || resultado.Datos == null || string.IsNullOrWhiteSpace(resultado.Datos.Token))
            {
                ModelState.AddModelError("", resultado.Codigo == 401
                    ? "Correo o contraseña incorrectos." : resultado.Mensaje ?? "No fue posible autenticar.");
                modelo.Password = "";
                return View(modelo);
            }
            var usuario = resultado.Datos.Usuario;
            Session["Token"] = resultado.Datos.Token;
            Session["UsuarioId"] = usuario.Id;
            Session["NombreUsuario"] = usuario.Nombre;
            Session["Rol"] = usuario.Rol;
            return RedirectToAction("Index", "Dashboard");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Login");
        }
    }
}
