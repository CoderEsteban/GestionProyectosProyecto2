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
    public class ProyectosController : Controller
    {
        private readonly ApiCliente api = new ApiCliente();
        private bool Admin { get { return (string)Session["Rol"] == "Administrador"; } }

        [HttpGet]
        public ActionResult Index()
        {
            var r = api.Solicitar<List<ProyectoVista>>("GET", "api/proyectos");
            if (!r.Ok) ViewBag.Error = r.Mensaje;
            return View(r.Datos ?? new List<ProyectoVista>());
        }

        [HttpGet]
        public ActionResult Detalle(int id)
        {
            var r = api.Solicitar<ProyectoVista>("GET", "api/proyectos/" + id);
            if (!r.Ok || r.Datos == null) return HttpNotFound();
            var tareas = api.Solicitar<List<TareaVista>>("GET", "api/proyectos/" + id + "/tareas");
            if (!tareas.Ok) ViewBag.Error = tareas.Mensaje;
            return View(new ProyectoDetalleVista { Proyecto = r.Datos, Tareas = tareas.Datos ?? new List<TareaVista>() });
        }

        [Acceso(SoloAdministrador = true), HttpGet]
        public ActionResult Nuevo()
        {
            CargarCatalogos(0, 0);
            return View("Formulario", new ProyectoFormulario { FechaInicio = DateTime.Today.ToString("yyyy-MM-dd") });
        }

        [Acceso(SoloAdministrador = true), HttpPost, ValidateAntiForgeryToken]
        public ActionResult Nuevo(ProyectoFormulario modelo)
        {
            ValidarFechas(modelo);
            if (!ModelState.IsValid) { CargarCatalogos(modelo.IdEstado, modelo.IdResponsable); return View("Formulario", modelo); }
            var r = api.Solicitar<CreacionRespuesta>("POST", "api/proyectos", ModeloApi(modelo));
            if (!r.Ok)
            {
                ModelState.AddModelError("", r.Mensaje); CargarCatalogos(modelo.IdEstado, modelo.IdResponsable);
                return View("Formulario", modelo);
            }
            TempData["Ok"] = "Proyecto creado.";
            return RedirectToAction("Index");
        }

        [Acceso(SoloAdministrador = true), HttpGet]
        public ActionResult Editar(int id)
        {
            var r = api.Solicitar<ProyectoVista>("GET", "api/proyectos/" + id);
            if (!r.Ok || r.Datos == null) return HttpNotFound();
            CargarCatalogos(r.Datos.IdEstado, r.Datos.IdResponsable);
            return View("Formulario", new ProyectoFormulario
            {
                Id = id, Nombre = r.Datos.Nombre, Descripcion = r.Datos.Descripcion,
                FechaInicio = Fechas.Iso(r.Datos.FechaInicio),
                FechaFinEstimada = Fechas.Iso(r.Datos.FechaFinEstimada),
                IdEstado = r.Datos.IdEstado, IdResponsable = r.Datos.IdResponsable
            });
        }

        [Acceso(SoloAdministrador = true), HttpPost, ValidateAntiForgeryToken]
        public ActionResult Editar(ProyectoFormulario modelo)
        {
            ValidarFechas(modelo);
            if (!ModelState.IsValid) { CargarCatalogos(modelo.IdEstado, modelo.IdResponsable); return View("Formulario", modelo); }
            var r = api.Solicitar<ResultadoSimple>("PUT", "api/proyectos/" + modelo.Id, ModeloApi(modelo));
            if (!r.Ok)
            {
                ModelState.AddModelError("", r.Mensaje); CargarCatalogos(modelo.IdEstado, modelo.IdResponsable);
                return View("Formulario", modelo);
            }
            TempData["Ok"] = "Proyecto actualizado.";
            return RedirectToAction("Index");
        }

        [Acceso(SoloAdministrador = true), HttpPost, ValidateAntiForgeryToken]
        public ActionResult Cerrar(int id)
        {
            var r = api.Solicitar<ResultadoSimple>("DELETE", "api/proyectos/" + id);
            TempData[r.Ok ? "Ok" : "Error"] = r.Ok ? "Proyecto cerrado." : r.Mensaje;
            return RedirectToAction("Index");
        }

        private void ValidarFechas(ProyectoFormulario m)
        {
            DateTime inicio, fin;
            if (!DateTime.TryParseExact(m.FechaInicio, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out inicio)) ModelState.AddModelError("FechaInicio", "Fecha de inicio inválida.");
            if (!string.IsNullOrEmpty(m.FechaFinEstimada) &&
                !DateTime.TryParseExact(m.FechaFinEstimada, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out fin)) ModelState.AddModelError("FechaFinEstimada", "Fecha estimada inválida.");
        }
        private object ModeloApi(ProyectoFormulario m)
        {
            return new { m.Nombre, m.Descripcion, m.FechaInicio,
                FechaFinEstimada = string.IsNullOrWhiteSpace(m.FechaFinEstimada) ? null : m.FechaFinEstimada,
                m.IdEstado, m.IdResponsable };
        }
        private void CargarCatalogos(int estado, int responsable)
        {
            var e = api.Solicitar<List<CatalogoVista>>("GET", "api/catalogos/estados-proyecto");
            var u = api.Solicitar<List<UsuarioVista>>("GET", "api/usuarios");
            ViewBag.Estados = new SelectList(e.Datos ?? new List<CatalogoVista>(), "Id", "Nombre", estado);
            ViewBag.Responsables = new SelectList((u.Datos ?? new List<UsuarioVista>()).Where(x => x.Activo), "Id", "Nombre", responsable);
        }
    }
}
