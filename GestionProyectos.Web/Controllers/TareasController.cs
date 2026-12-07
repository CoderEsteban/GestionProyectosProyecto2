using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using GestionProyectos.Web.Filters;
using GestionProyectos.Web.Models;
using GestionProyectos.Web.Services;

namespace GestionProyectos.Web.Controllers
{
    [Acceso]
    public class TareasController : Controller
    {
        private readonly ApiCliente api = new ApiCliente();
        private bool Admin { get { return (string)Session["Rol"] == "Administrador"; } }
        private int MiId { get { return (int)Session["UsuarioId"]; } }

        [HttpGet]
        public ActionResult Index(int? proyectoId)
        {
            string ruta = "api/tareas" + (proyectoId.HasValue ? "?proyectoId=" + proyectoId.Value : "");
            var r = api.Solicitar<List<TareaVista>>("GET", ruta);
            if (!r.Ok) ViewBag.Error = r.Mensaje;
            ViewBag.ProyectoId = proyectoId;
            return View(r.Datos ?? new List<TareaVista>());
        }

        [Acceso(SoloAdministrador = true)]
        [HttpGet]
        public ActionResult Nuevo(int? proyectoId)
        {
            CargarCatalogos(proyectoId ?? 0, 0, 0, Admin ? (int?)null : MiId);
            return View("Formulario", new TareaFormulario { IdProyecto = proyectoId ?? 0, IdAsignado = Admin ? (int?)null : MiId });
        }

        [Acceso(SoloAdministrador = true)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Nuevo(TareaFormulario modelo)
        {
            if (!Admin) modelo.IdAsignado = MiId;
            ValidarFecha(modelo);
            if (!ModelState.IsValid)
            {
                CargarCatalogos(modelo.IdProyecto, modelo.IdEstado, modelo.IdPrioridad, modelo.IdAsignado);
                return View("Formulario", modelo);
            }
            var r = api.Solicitar<CreacionRespuesta>("POST", "api/tareas", ModeloApi(modelo));
            if (!r.Ok)
            {
                ModelState.AddModelError("", r.Mensaje);
                CargarCatalogos(modelo.IdProyecto, modelo.IdEstado, modelo.IdPrioridad, modelo.IdAsignado);
                return View("Formulario", modelo);
            }
            TempData["Ok"] = "Tarea creada.";
            return RedirectToAction("Index", new { proyectoId = modelo.IdProyecto });
        }

        [HttpGet]
        public ActionResult Editar(int id)
        {
            var r = api.Solicitar<TareaVista>("GET", "api/tareas/" + id);
            if (!r.Ok || r.Datos == null) return HttpNotFound();
            CargarCatalogos(r.Datos.IdProyecto, r.Datos.IdEstado, r.Datos.IdPrioridad, r.Datos.IdAsignado);
            return View("Formulario", new TareaFormulario
            {
                Id = r.Datos.Id, IdProyecto = r.Datos.IdProyecto, Titulo = r.Datos.Titulo,
                Descripcion = r.Datos.Descripcion, IdAsignado = r.Datos.IdAsignado,
                IdEstado = r.Datos.IdEstado, IdPrioridad = r.Datos.IdPrioridad,
                FechaVencimiento = Fechas.Iso(r.Datos.FechaVencimiento)
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Editar(TareaFormulario modelo)
        {
            if (!Admin)
            {
                var original = api.Solicitar<TareaVista>("GET", "api/tareas/" + modelo.Id);
                if (!original.Ok || original.Datos == null) return HttpNotFound();
                if (original.Datos.IdAsignado != MiId) return new HttpStatusCodeResult(403);
                modelo.IdProyecto = original.Datos.IdProyecto;
                modelo.Titulo = original.Datos.Titulo;
                modelo.Descripcion = original.Datos.Descripcion;
                modelo.IdAsignado = original.Datos.IdAsignado;
                modelo.FechaVencimiento = Fechas.Iso(original.Datos.FechaVencimiento);
                ModelState.Remove("IdProyecto");
                ModelState.Remove("Titulo");
                ModelState.Remove("Descripcion");
                ModelState.Remove("IdAsignado");
                ModelState.Remove("FechaVencimiento");
            }
            ValidarFecha(modelo);
            if (!ModelState.IsValid)
            {
                CargarCatalogos(modelo.IdProyecto, modelo.IdEstado, modelo.IdPrioridad, modelo.IdAsignado);
                return View("Formulario", modelo);
            }
            var r = api.Solicitar<ResultadoSimple>("PUT", "api/tareas/" + modelo.Id, ModeloApi(modelo));
            if (!r.Ok)
            {
                ModelState.AddModelError("", r.Mensaje);
                CargarCatalogos(modelo.IdProyecto, modelo.IdEstado, modelo.IdPrioridad, modelo.IdAsignado);
                return View("Formulario", modelo);
            }
            TempData["Ok"] = "Tarea actualizada.";
            return RedirectToAction("Index", new { proyectoId = modelo.IdProyecto });
        }

        [Acceso(SoloAdministrador = true)]
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Eliminar(int id, int? proyectoId)
        {
            var r = api.Solicitar<ResultadoSimple>("DELETE", "api/tareas/" + id);
            TempData[r.Ok ? "Ok" : "Error"] = r.Ok ? "Tarea eliminada." : r.Mensaje;
            return RedirectToAction("Index", new { proyectoId = proyectoId });
        }

        private void ValidarFecha(TareaFormulario m)
        {
            DateTime fecha;
            if (!string.IsNullOrWhiteSpace(m.FechaVencimiento) &&
                !DateTime.TryParseExact(m.FechaVencimiento, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out fecha))
                ModelState.AddModelError("FechaVencimiento", "Fecha de vencimiento inválida.");
        }
        private object ModeloApi(TareaFormulario m)
        {
            return new { m.IdProyecto, m.Titulo, m.Descripcion, m.IdAsignado, m.IdEstado,
                m.IdPrioridad, FechaVencimiento = string.IsNullOrWhiteSpace(m.FechaVencimiento) ? null : m.FechaVencimiento };
        }
        private void CargarCatalogos(int proyecto, int estado, int prioridad, int? asignado)
        {
            var p = api.Solicitar<List<ProyectoVista>>("GET", "api/proyectos");
            var e = api.Solicitar<List<CatalogoVista>>("GET", "api/catalogos/estados-tarea");
            var pr = api.Solicitar<List<CatalogoVista>>("GET", "api/catalogos/prioridades");
            ViewBag.Proyectos = new SelectList(p.Datos ?? new List<ProyectoVista>(), "Id", "Nombre", proyecto);
            ViewBag.Estados = new SelectList(e.Datos ?? new List<CatalogoVista>(), "Id", "Nombre", estado);
            ViewBag.Prioridades = new SelectList(pr.Datos ?? new List<CatalogoVista>(), "Id", "Nombre", prioridad);
            if (Admin)
            {
                var u = api.Solicitar<List<UsuarioVista>>("GET", "api/usuarios");
                ViewBag.Asignados = new SelectList((u.Datos ?? new List<UsuarioVista>()).Where(x => x.Activo),
                    "Id", "Nombre", asignado);
            }
            ViewBag.Admin = Admin;
        }
    }
}
