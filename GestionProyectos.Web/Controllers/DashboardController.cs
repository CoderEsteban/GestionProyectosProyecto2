using System.Collections.Generic;
using System.Web.Mvc;
using GestionProyectos.Web.Filters;
using GestionProyectos.Web.Models;
using GestionProyectos.Web.Services;

namespace GestionProyectos.Web.Controllers
{
    [Acceso]
    public class DashboardController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            var r = new ApiCliente().Solicitar<IndicadoresVista>("GET", "api/dashboard/indicadores");
            if (!r.Ok)
            {
                ViewBag.Error = r.Mensaje;
                return View(new IndicadoresVista { TareasPorEstado = new Dictionary<string,int>() });
            }
            return View(r.Datos ?? new IndicadoresVista { TareasPorEstado = new Dictionary<string,int>() });
        }
    }
}
