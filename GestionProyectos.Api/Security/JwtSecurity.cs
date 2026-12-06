using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Web;
using System.Web.Http;
using System.Web.Http.Controllers;
using GestionProyectos.Api.Models;
using GestionProyectos.Api.Data;
using Microsoft.IdentityModel.Tokens;

namespace GestionProyectos.Api.Security
{
    public static class JwtSecurity
    {
        private const string Issuer = "GestionProyectos.Api";
        private const string Audience = "GestionProyectos.Web";

        private static SymmetricSecurityKey Clave()
        {
            string ruta = HttpContext.Current.Server.MapPath("~/App_Data/jwt.key");
            if (!File.Exists(ruta)) throw new InvalidOperationException("Falta App_Data/jwt.key. Ejecute instalar.ps1.");
            byte[] secret = Convert.FromBase64String(File.ReadAllText(ruta).Trim());
            if (secret.Length < 32) throw new InvalidOperationException("JWT secret debe tener al menos 32 bytes.");
            return new SymmetricSecurityKey(secret);
        }

        public static string Emitir(UsuarioVista usuario)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                new Claim(ClaimTypes.Name, usuario.Nombre),
                new Claim(ClaimTypes.Role, usuario.Rol)
            };
            var key = Clave();
            var token = new JwtSecurityToken(
                issuer: Issuer, audience: Audience, claims: claims,
                notBefore: DateTime.UtcNow, expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public static bool Validar(string token, out ClaimsPrincipal usuario)
        {
            usuario = null;
            try
            {
                var parametros = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = Issuer,
                    ValidateAudience = true,
                    ValidAudience = Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = Clave(),
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    RequireSignedTokens = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    RoleClaimType = ClaimTypes.Role,
                    NameClaimType = ClaimTypes.Name
                };
                SecurityToken validado;
                var result = new JwtSecurityTokenHandler().ValidateToken(token, parametros, out validado);
                usuario = result as ClaimsPrincipal;
                return usuario != null;
            }
            catch { return false; }
        }

        public static int Id(ClaimsPrincipal usuario)
        {
            return int.Parse(usuario.FindFirst(ClaimTypes.NameIdentifier).Value);
        }
    }

    // El filtro se ejecuta en la API, no solo en MVC.
    public class JwtAuthorizeAttribute : AuthorizeAttribute
    {
        protected override bool IsAuthorized(HttpActionContext contexto)
        {
            var h = contexto.Request.Headers.Authorization;
            if (h == null || !string.Equals(h.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase))
                return false;
            ClaimsPrincipal usuario;
            if (!JwtSecurity.Validar(h.Parameter, out usuario)) return false;
            // Comprobar rol y estado contra SQL para revocar cambios de permisos.
            try
            {
                int id = JwtSecurity.Id(usuario);
                var actual = new GestionRepository().Usuarios(id).FirstOrDefault();
                if (actual == null || !actual.Activo ||
                    !string.Equals(actual.Rol, usuario.FindFirst(ClaimTypes.Role).Value,
                        StringComparison.Ordinal)) return false;
            }
            catch { return false; }
            if (!string.IsNullOrWhiteSpace(Roles) &&
                !Roles.Split(',').Select(x => x.Trim()).Any(usuario.IsInRole)) return false;
            contexto.RequestContext.Principal = usuario;
            Thread.CurrentPrincipal = usuario;
            if (HttpContext.Current != null) HttpContext.Current.User = usuario;
            return true;
        }
    }
}
