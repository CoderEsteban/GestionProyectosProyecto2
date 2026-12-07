using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace GestionProyectos.Web.Models
{
    // DTO del cliente MVC: no contienen accesos a SQL Server.
    public class UsuarioVista
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Email { get; set; }
        public int IdRol { get; set; }
        public string Rol { get; set; }
        public string FechaRegistro { get; set; }
        public bool Activo { get; set; }
    }
    public class ProyectoVista
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public string FechaInicio { get; set; }
        public string FechaFinEstimada { get; set; }
        public int IdEstado { get; set; }
        public string Estado { get; set; }
        public int IdResponsable { get; set; }
        public string Responsable { get; set; }
        public string FechaCreacion { get; set; }
    }
    public class TareaVista
    {
        public int Id { get; set; }
        public int IdProyecto { get; set; }
        public string Proyecto { get; set; }
        public string Titulo { get; set; }
        public string Descripcion { get; set; }
        public int? IdAsignado { get; set; }
        public string Asignado { get; set; }
        public int IdEstado { get; set; }
        public string Estado { get; set; }
        public int IdPrioridad { get; set; }
        public string Prioridad { get; set; }
        public string FechaCreacion { get; set; }
        public string FechaVencimiento { get; set; }
    }
    public class CatalogoVista
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
    }
    public class IndicadoresVista
    {
        public int ProyectosActivos { get; set; }
        public int TareasAsignadas { get; set; }
        public Dictionary<string, int> TareasPorEstado { get; set; }
    }
    public class LoginRespuesta
    {
        public string Token { get; set; }
        public UsuarioVista Usuario { get; set; }
        public int ExpiraEnMinutos { get; set; }
    }
    public class CreacionRespuesta
    {
        public int Id { get; set; }
    }
    public class ResultadoSimple
    {
        public bool ok { get; set; }
    }
    public class LoginFormulario
    {
        [Required(ErrorMessage = "Ingrese el correo.")]
        [EmailAddress(ErrorMessage = "Correo no válido.")]
        public string Email { get; set; }
        [Required(ErrorMessage = "Ingrese la contraseña.")]
        public string Password { get; set; }
    }
    public class UsuarioFormulario
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Ingrese el nombre.")]
        [StringLength(100)]
        public string Nombre { get; set; }
        [Required, EmailAddress, StringLength(150)]
        public string Email { get; set; }
        public string Password { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Seleccione un rol.")]
        public int IdRol { get; set; }
        public bool Activo { get; set; }
    }
    public class ProyectoFormulario
    {
        public int Id { get; set; }
        [Required, StringLength(150)]
        public string Nombre { get; set; }
        [Required, StringLength(1000)]
        public string Descripcion { get; set; }
        [Required(ErrorMessage = "Ingrese fecha de inicio.")]
        public string FechaInicio { get; set; }
        public string FechaFinEstimada { get; set; }
        [Range(1, int.MaxValue)]
        public int IdEstado { get; set; }
        [Range(1, int.MaxValue)]
        public int IdResponsable { get; set; }
    }
    public class TareaFormulario
    {
        public int Id { get; set; }
        [Range(1, int.MaxValue)]
        public int IdProyecto { get; set; }
        [Required, StringLength(150)]
        public string Titulo { get; set; }
        [StringLength(1000)]
        public string Descripcion { get; set; }
        public int? IdAsignado { get; set; }
        [Range(1, int.MaxValue)]
        public int IdEstado { get; set; }
        [Range(1, int.MaxValue)]
        public int IdPrioridad { get; set; }
        public string FechaVencimiento { get; set; }
    }
    public class ProyectoDetalleVista
    {
        public ProyectoVista Proyecto { get; set; }
        public List<TareaVista> Tareas { get; set; }
    }
    public static class Fechas
    {
        public static string Dia(string valor)
        {
            DateTime fecha;
            return DateTime.TryParse(valor, out fecha) ? fecha.ToString("dd/MM/yyyy") : "—";
        }
        public static string Iso(string valor)
        {
            DateTime fecha;
            return DateTime.TryParse(valor, out fecha) ? fecha.ToString("yyyy-MM-dd") : "";
        }
    }
}
