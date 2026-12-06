using System.Configuration;
using System.Data.SqlClient;

namespace GestionProyectos.Api.Data
{
    public class ConexionDb
    {
        private readonly string connectionString;

        public ConexionDb()
        {
            connectionString = ConfigurationManager
                .ConnectionStrings["GestionProyectosDB"]
                .ConnectionString;
        }

        public SqlConnection CrearConexion()
        {
            return new SqlConnection(connectionString);
        }
    }
}