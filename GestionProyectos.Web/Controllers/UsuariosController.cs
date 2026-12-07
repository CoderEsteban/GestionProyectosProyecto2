using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using GestionProyectos.Web.Filters;
using GestionProyectos.Web.Models;
using GestionProyectos.Web.Services;

namespace GestionProyectos.Web.Controllers
{
    [Acceso(SoloAdministrador = true)]
    public class UsuariosController : Controller
    {
        private readonly ApiCliente api = new ApiCliente();

        [HttpGet]
        public ActionResult Index()
        {
            var r = api.Solicitar<List<UsuarioVista>>("GET", "api/usuarios");
            if (!r.Ok) ViewBag.Error = r.Mensaje;
            return View(r.Datos ?? new List<UsuarioVista>());
        }

        [HttpGet]
        public ActionResult Nuevo()
        {
            CargarRoles(0);
            return View("Formulario", new UsuarioFormulario { Activo = true });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Nuevo(UsuarioFormulario modelo)
        {
            if (string.IsNullOrWhiteSpace(modelo.Password) || modelo.Password.Length < 8)
                ModelState.AddModelError("Password", "Contraseña de mínimo 8 caracteres.");
            if (!ModelState.IsValid) { CargarRoles(modelo.IdRol); return View("Formulario", modelo); }
            var r = api.Solicitar<CreacionRespuesta>("POST", "api/usuarios", modelo);
            if (!r.Ok)
            {
                ModelState.AddModelError("", r.Mensaje); CargarRoles(modelo.IdRol);
                return View("Formulario", modelo);
            }
            TempData["Ok"] = "Usuario creado.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult Editar(int id)
        {
            var r = api.Solicitar<UsuarioVista>("GET", "api/usuarios/" + id);
            if (!r.Ok || r.Datos == null) return HttpNotFound();
            CargarRoles(r.Datos.IdRol);
            return View("Formulario", new UsuarioFormulario
            {
                Id = r.Datos.Id, Nombre = r.Datos.Nombre, Email = r.Datos.Email,
                IdRol = r.Datos.IdRol, Activo = r.Datos.Activo
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Editar(UsuarioFormulario modelo)
        {
            if (!ModelState.IsValid) { CargarRoles(modelo.IdRol); return View("Formulario", modelo); }
            var r = api.Solicitar<ResultadoSimple>("PUT", "api/usuarios/" + modelo.Id, modelo);
            if (!r.Ok)
            {
                ModelState.AddModelError("", r.Mensaje); CargarRoles(modelo.IdRol);
                return View("Formulario", modelo);
            }
            TempData["Ok"] = "Usuario actualizado.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Desactivar(int id)
        {
            var r = api.Solicitar<ResultadoSimple>("DELETE", "api/usuarios/" + id);
            TempData[r.Ok ? "Ok" : "Error"] = r.Ok ? "Usuario desactivado." : r.Mensaje;
            return RedirectToAction("Index");
        }

        private void CargarRoles(int id)
        {
            var r = api.Solicitar<List<CatalogoVista>>("GET", "api/catalogos/roles");
            ViewBag.Roles = new SelectList(r.Datos ?? new List<CatalogoVista>(), "Id", "Nombre", id);
        }
    }
}
