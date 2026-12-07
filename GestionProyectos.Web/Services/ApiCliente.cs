using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;

namespace GestionProyectos.Web.Services
{
    public class ApiResultado<T>
    {
        public bool Ok { get; set; }
        public int Codigo { get; set; }
        public string Mensaje { get; set; }
        public T Datos { get; set; }
    }

    public class ApiCliente
    {
        private readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 5000000 };

        // Esta clase es la única vía desde MVC a la API. No hay cadenas SQL en Web.
        public ApiResultado<T> Solicitar<T>(string metodo, string ruta, object contenido = null)
        {
            string baseUrl = ConfigurationManager.AppSettings["GestionApiUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl))
                return new ApiResultado<T> { Codigo = 0, Mensaje = "Configure GestionApiUrl en Web.config." };

            var url = new Uri(new Uri(baseUrl.TrimEnd('/') + "/"), ruta.TrimStart('/'));
            var solicitud = (HttpWebRequest)WebRequest.Create(url);
            solicitud.Method = metodo;
            solicitud.Accept = "application/json";
            solicitud.Timeout = 15000;
            solicitud.ReadWriteTimeout = 15000;

            string token = HttpContext.Current.Session["Token"] as string;
            if (!string.IsNullOrWhiteSpace(token))
                solicitud.Headers[HttpRequestHeader.Authorization] = "Bearer " + token;

            if (contenido != null)
            {
                solicitud.ContentType = "application/json; charset=utf-8";
                byte[] bytes = Encoding.UTF8.GetBytes(json.Serialize(contenido));
                solicitud.ContentLength = bytes.Length;
                using (var flujo = solicitud.GetRequestStream()) flujo.Write(bytes, 0, bytes.Length);
            }
            try
            {
                using (var respuesta = (HttpWebResponse)solicitud.GetResponse())
                {
                    string cuerpo = Leer(respuesta);
                    return new ApiResultado<T>
                    {
                        Ok = true,
                        Codigo = (int)respuesta.StatusCode,
                        Datos = string.IsNullOrWhiteSpace(cuerpo) ? default(T) : json.Deserialize<T>(cuerpo)
                    };
                }
            }
            catch (WebException ex)
            {
                var respuesta = ex.Response as HttpWebResponse;
                int codigo = respuesta == null ? 0 : (int)respuesta.StatusCode;
                string texto = respuesta == null ? "" : Leer(respuesta);
                if (respuesta != null) respuesta.Close();
                return new ApiResultado<T>
                {
                    Codigo = codigo,
                    Mensaje = ErrorLegible(texto, codigo, ex.Message)
                };
            }
            catch (Exception ex)
            {
                return new ApiResultado<T> { Codigo = 0, Mensaje = "Error de comunicación con API: " + ex.Message };
            }
        }

        private static string Leer(HttpWebResponse respuesta)
        {
            using (var flujo = respuesta.GetResponseStream())
            using (var lector = new StreamReader(flujo)) return lector.ReadToEnd();
        }

        private string ErrorLegible(string cuerpo, int codigo, string defecto)
        {
            if (codigo == 401) return "Sesión sin autorización o token vencido. Inicie sesión nuevamente.";
            if (codigo == 403) return "Su rol no permite esta operación.";
            if (codigo == 404) return "Registro no encontrado o no disponible para su usuario.";
            try
            {
                var datos = json.Deserialize<ErrorApi>(cuerpo);
                if (datos != null && !string.IsNullOrWhiteSpace(datos.Message)) return datos.Message;
            }
            catch { }
            return codigo == 0 ? defecto : "Error de API (HTTP " + codigo + ").";
        }
        private class ErrorApi { public string Message { get; set; } }
    }
}
