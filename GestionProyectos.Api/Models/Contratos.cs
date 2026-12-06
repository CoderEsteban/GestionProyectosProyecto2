using System;
using System.ComponentModel.DataAnnotations;

namespace GestionProyectos.Api.Models
{
    public class LoginSolicitud
    {
        [Required, EmailAddress]
        public string Email { get; set; }
        [Required]
        public string Password { get; set; }
    }

    public class UsuarioVista
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Email { get; set; }
        public int IdRol { get; set; }
        public string Rol { get; set; }
        public DateTime FechaRegistro { get; set; }
        public bool Activo { get; set; }
    }

    public class UsuarioEntrada
    {
        [Required, StringLength(100)]
        public string Nombre { get; set; }
        [Required, EmailAddress, StringLength(150)]
        public string Email { get; set; }
        // Requerida al crear; opcional al editar.
        public string Password { get; set; }
        [Range(1, int.MaxValue)]
        public int IdRol { get; set; }
        public bool Activo { get; set; } = true;
    }

    public class ProyectoVista
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime? FechaFinEstimada { get; set; }
        public int IdEstado { get; set; }
        public string Estado { get; set; }
        public int IdResponsable { get; set; }
        public string Responsable { get; set; }
        public DateTime FechaCreacion { get; set; }
    }

    public class ProyectoEntrada
    {
        [Required, StringLength(150)]
        public string Nombre { get; set; }
        [Required, StringLength(1000)]
        public string Descripcion { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime? FechaFinEstimada { get; set; }
        [Range(1, int.MaxValue)]
        public int IdEstado { get; set; }
        [Range(1, int.MaxValue)]
        public int IdResponsable { get; set; }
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
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaVencimiento { get; set; }
    }

    public class TareaEntrada
    {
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
        public DateTime? FechaVencimiento { get; set; }
    }

    public class IndicadoresVista
    {
        public int ProyectosActivos { get; set; }
        public int TareasAsignadas { get; set; }
        public System.Collections.Generic.Dictionary<string, int> TareasPorEstado { get; set; }
    }

    public class CatalogoVista
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
    }
}
