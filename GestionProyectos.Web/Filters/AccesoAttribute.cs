using System;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace GestionProyectos.Web.Filters
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public class AccesoAttribute : AuthorizeAttribute
    {
        public bool SoloAdministrador { get; set; }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            var sesion = httpContext.Session;
            if (sesion == null || string.IsNullOrWhiteSpace(sesion["Token"] as string) || sesion["UsuarioId"] == null)
                return false;

            return !SoloAdministrador || string.Equals(
                Convert.ToString(sesion["Rol"]),
                "Administrador",
                StringComparison.OrdinalIgnoreCase);
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            var sesion = filterContext.HttpContext.Session;
            if (sesion == null || sesion["Token"] == null || sesion["UsuarioId"] == null)
            {
                filterContext.Result = new RedirectToRouteResult(
                    new RouteValueDictionary(new { controller = "Account", action = "Login" }));
            }
            else
            {
                filterContext.Result = new HttpStatusCodeResult(403, "Acceso exclusivo para administradores");
            }
        }
    }
}
