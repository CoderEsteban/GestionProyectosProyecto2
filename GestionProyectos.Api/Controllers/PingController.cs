using System;
using System.Data.SqlClient;
using System.Web.Http;
using GestionProyectos.Api.Data;

namespace GestionProyectos.Api.Controllers
{
    [RoutePrefix("api/ping")]
    public class PingController : ApiController
    {
        [HttpGet]
        [Route("")]
        public IHttpActionResult Get()
        {
            try
            {
                ConexionDb db = new ConexionDb();

                using (SqlConnection conexion = db.CrearConexion())
                {
                    conexion.Open();

                    using (SqlCommand comando = new SqlCommand(
                        "SELECT COUNT(*) FROM dbo.Usuarios",
                        conexion))
                    {
                        int total = Convert.ToInt32(
                            comando.ExecuteScalar());

                        return Ok(new
                        {
                            ok = true,
                            mensaje = "API conectada a SQL Server",
                            usuarios = total
                        });
                    }
                }
            }
            catch (Exception)
            {
                return InternalServerError();
            }
        }
    }
}