using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using GestionProyectos.Api.Models;
using GestionProyectos.Api.Security;

namespace GestionProyectos.Api.Data
{
    public class GestionRepository
    {
        private readonly ConexionDb db = new ConexionDb();

        private static void Param(SqlCommand cmd, string nombre, SqlDbType tipo, object valor)
        {
            cmd.Parameters.Add(nombre, tipo).Value = valor ?? DBNull.Value;
        }

        private static string Texto(SqlDataReader r, string campo)
        {
            return r[campo] == DBNull.Value ? null : r[campo].ToString();
        }

        private static int? EnteroNulo(SqlDataReader r, string campo)
        {
            return r[campo] == DBNull.Value ? (int?)null : (int)r[campo];
        }

        private static DateTime? FechaNula(SqlDataReader r, string campo)
        {
            return r[campo] == DBNull.Value ? (DateTime?)null : (DateTime)r[campo];
        }

        private static UsuarioVista UsuarioDe(SqlDataReader r)
        {
            return new UsuarioVista
            {
                Id = (int)r["Id"], Nombre = Texto(r,"Nombre"), Email = Texto(r,"Email"),
                IdRol = (int)r["IdRol"], Rol = Texto(r,"Rol"),
                FechaRegistro = (DateTime)r["FechaRegistro"], Activo = (bool)r["Activo"]
            };
        }

        private static ProyectoVista ProyectoDe(SqlDataReader r)
        {
            return new ProyectoVista
            {
                Id = (int)r["Id"], Nombre = Texto(r,"Nombre"), Descripcion = Texto(r,"Descripcion"),
                FechaInicio = (DateTime)r["FechaInicio"], FechaFinEstimada = FechaNula(r,"FechaFinEstimada"),
                IdEstado = (int)r["IdEstado"], Estado = Texto(r,"Estado"),
                IdResponsable = (int)r["IdResponsable"], Responsable = Texto(r,"Responsable"),
                FechaCreacion = (DateTime)r["FechaCreacion"]
            };
        }

        private static TareaVista TareaDe(SqlDataReader r)
        {
            return new TareaVista
            {
                Id = (int)r["Id"], IdProyecto = (int)r["IdProyecto"], Proyecto = Texto(r,"Proyecto"),
                Titulo = Texto(r,"Titulo"), Descripcion = Texto(r,"Descripcion"),
                IdAsignado = EnteroNulo(r,"IdAsignado"), Asignado = Texto(r,"Asignado"),
                IdEstado = (int)r["IdEstado"], Estado = Texto(r,"Estado"),
                IdPrioridad = (int)r["IdPrioridad"], Prioridad = Texto(r,"Prioridad"),
                FechaCreacion = (DateTime)r["FechaCreacion"], FechaVencimiento = FechaNula(r,"FechaVencimiento")
            };
        }

        private int EscalarInt(string sql, Action<SqlCommand> agregar = null)
        {
            using (var cn = db.CrearConexion())
            using (var cmd = new SqlCommand(sql, cn))
            {
                if (agregar != null) agregar(cmd);
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private bool Existe(string sql, Action<SqlCommand> agregar = null)
        {
            return EscalarInt(sql, agregar) != 0;
        }

        public UsuarioVista Login(string email, string password)
        {
            const string sql = @"SELECT u.Id,u.Nombre,u.Email,u.ContrasenaHash,u.IdRol,r.Nombre AS Rol,
                        u.FechaRegistro,u.Activo FROM dbo.Usuarios u
                        INNER JOIN dbo.Roles r ON r.Id=u.IdRol WHERE u.Email=@Email";
            using (var cn = db.CrearConexion())
            using (var cmd = new SqlCommand(sql, cn))
            {
                Param(cmd,"@Email",SqlDbType.NVarChar,email.Trim());
                cn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read() || !(bool)r["Activo"] ||
                        !PasswordSecurity.Verificar(password, (string)r["ContrasenaHash"])) return null;
                    return UsuarioDe(r);
                }
            }
        }

        public List<UsuarioVista> Usuarios(int? id = null)
        {
            var lista = new List<UsuarioVista>();
            const string sql = @"SELECT u.Id,u.Nombre,u.Email,u.IdRol,r.Nombre AS Rol,u.FechaRegistro,u.Activo
                         FROM dbo.Usuarios u JOIN dbo.Roles r ON r.Id=u.IdRol
                         WHERE (@Id IS NULL OR u.Id=@Id) ORDER BY u.Id";
            using (var cn = db.CrearConexion())
            using (var cmd = new SqlCommand(sql, cn))
            {
                Param(cmd,"@Id",SqlDbType.Int,id.HasValue ? (object)id.Value : DBNull.Value);
                cn.Open();
                using (var r = cmd.ExecuteReader()) while (r.Read()) lista.Add(UsuarioDe(r));
            }
            return lista;
        }

        private void ValidarUsuario(UsuarioEntrada u, int id)
        {
            if (u == null || string.IsNullOrWhiteSpace(u.Nombre) || string.IsNullOrWhiteSpace(u.Email))
                throw new ArgumentException("Nombre y correo son obligatorios.");
            if (!Existe("SELECT COUNT(*) FROM dbo.Roles WHERE Id=@R", c => Param(c,"@R",SqlDbType.Int,u.IdRol)))
                throw new ArgumentException("Rol no válido.");
            if (Existe("SELECT COUNT(*) FROM dbo.Usuarios WHERE Email=@E AND Id<>@Id", c =>
                { Param(c,"@E",SqlDbType.NVarChar,u.Email.Trim()); Param(c,"@Id",SqlDbType.Int,id); }))
                throw new ArgumentException("El correo ya está registrado.");
        }

        public int CrearUsuario(UsuarioEntrada u)
        {
            ValidarUsuario(u, 0);
            if (string.IsNullOrEmpty(u.Password) || u.Password.Length < 8)
                throw new ArgumentException("La contraseña debe tener al menos 8 caracteres.");
            const string sql = @"INSERT INTO dbo.Usuarios(Nombre,Email,ContrasenaHash,IdRol,Activo)
                        VALUES(@N,@E,@H,@R,@A); SELECT CAST(SCOPE_IDENTITY() AS INT)";
            using (var cn = db.CrearConexion())
            using (var cmd = new SqlCommand(sql, cn))
            {
                Param(cmd,"@N",SqlDbType.NVarChar,u.Nombre.Trim());
                Param(cmd,"@E",SqlDbType.NVarChar,u.Email.Trim());
                Param(cmd,"@H",SqlDbType.NVarChar,PasswordSecurity.CrearHash(u.Password));
                Param(cmd,"@R",SqlDbType.Int,u.IdRol);
                Param(cmd,"@A",SqlDbType.Bit,u.Activo);
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public bool ActualizarUsuario(int id, UsuarioEntrada u)
        {
            ValidarUsuario(u,id);
            if (u.Password != null && u.Password.Length > 0 && u.Password.Length < 8)
                throw new ArgumentException("La contraseña debe tener al menos 8 caracteres.");
            const string sql = @"UPDATE dbo.Usuarios SET Nombre=@N,Email=@E,IdRol=@R,Activo=@A,
                    ContrasenaHash=COALESCE(@H,ContrasenaHash) WHERE Id=@Id";
            using (var cn = db.CrearConexion())
            using (var cmd = new SqlCommand(sql, cn))
            {
                Param(cmd,"@N",SqlDbType.NVarChar,u.Nombre.Trim());
                Param(cmd,"@E",SqlDbType.NVarChar,u.Email.Trim());
                Param(cmd,"@R",SqlDbType.Int,u.IdRol);
                Param(cmd,"@A",SqlDbType.Bit,u.Activo);
                Param(cmd,"@H",SqlDbType.NVarChar,string.IsNullOrEmpty(u.Password) ? null : PasswordSecurity.CrearHash(u.Password));
                Param(cmd,"@Id",SqlDbType.Int,id);
                cn.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        public bool DesactivarUsuario(int id)
        {
            using (var cn = db.CrearConexion())
            using (var cmd = new SqlCommand("UPDATE dbo.Usuarios SET Activo=0 WHERE Id=@Id",cn))
            {
                Param(cmd,"@Id",SqlDbType.Int,id); cn.Open();
                return cmd.ExecuteNonQuery()>0;
            }
        }

        public List<ProyectoVista> Proyectos(int? id, int usuarioId, bool admin)
        {
            var lista = new List<ProyectoVista>();
            const string sql = @"SELECT p.Id,p.Nombre,p.Descripcion,p.FechaInicio,p.FechaFinEstimada,p.IdEstado,
                       e.Nombre Estado,p.IdResponsable,u.Nombre Responsable,p.FechaCreacion
                FROM dbo.Proyectos p JOIN dbo.Estados e ON e.Id=p.IdEstado
                JOIN dbo.Usuarios u ON u.Id=p.IdResponsable
                WHERE (@Id IS NULL OR p.Id=@Id) AND
                (@Admin=1 OR p.IdResponsable=@Usuario OR EXISTS
                    (SELECT 1 FROM dbo.Tareas t WHERE t.IdProyecto=p.Id AND t.IdAsignado=@Usuario))
                ORDER BY p.Id DESC";
            using (var cn = db.CrearConexion())
            using (var cmd = new SqlCommand(sql,cn))
            {
                Param(cmd,"@Id",SqlDbType.Int,id.HasValue ? (object)id.Value : DBNull.Value);
                Param(cmd,"@Admin",SqlDbType.Bit,admin);
                Param(cmd,"@Usuario",SqlDbType.Int,usuarioId);
                cn.Open(); using (var r=cmd.ExecuteReader()) while(r.Read()) lista.Add(ProyectoDe(r));
            }
            return lista;
        }

        private void ValidarProyecto(ProyectoEntrada p)
        {
            if (p==null || string.IsNullOrWhiteSpace(p.Nombre) || string.IsNullOrWhiteSpace(p.Descripcion))
                throw new ArgumentException("Nombre y descripción son obligatorios.");
            if (p.FechaInicio == default(DateTime) ||
                (p.FechaFinEstimada.HasValue && p.FechaFinEstimada.Value.Date < p.FechaInicio.Date))
                throw new ArgumentException("Revise las fechas del proyecto.");
            if (!Existe("SELECT COUNT(*) FROM dbo.Estados WHERE Id=@I AND EntidadAplicacion=N'Proyecto'",c=>Param(c,"@I",SqlDbType.Int,p.IdEstado)))
                throw new ArgumentException("Estado de proyecto no válido.");
            if (!Existe("SELECT COUNT(*) FROM dbo.Usuarios WHERE Id=@I AND Activo=1",c=>Param(c,"@I",SqlDbType.Int,p.IdResponsable)))
                throw new ArgumentException("Responsable no válido o inactivo.");
        }

        private void ParamProyecto(SqlCommand cmd, ProyectoEntrada p)
        {
            Param(cmd,"@N",SqlDbType.NVarChar,p.Nombre.Trim());
            Param(cmd,"@D",SqlDbType.NVarChar,p.Descripcion.Trim());
            Param(cmd,"@Inicio",SqlDbType.Date,p.FechaInicio.Date);
            Param(cmd,"@Fin",SqlDbType.Date,p.FechaFinEstimada.HasValue ? (object)p.FechaFinEstimada.Value.Date : DBNull.Value);
            Param(cmd,"@Estado",SqlDbType.Int,p.IdEstado);
            Param(cmd,"@Resp",SqlDbType.Int,p.IdResponsable);
        }

        public int CrearProyecto(ProyectoEntrada p)
        {
            ValidarProyecto(p);
            const string sql = @"INSERT INTO dbo.Proyectos(Nombre,Descripcion,FechaInicio,FechaFinEstimada,IdEstado,IdResponsable)
                        VALUES(@N,@D,@Inicio,@Fin,@Estado,@Resp); SELECT CAST(SCOPE_IDENTITY() AS INT)";
            using(var cn=db.CrearConexion()) using(var cmd=new SqlCommand(sql,cn))
            { ParamProyecto(cmd,p); cn.Open(); return Convert.ToInt32(cmd.ExecuteScalar()); }
        }

        public bool ActualizarProyecto(int id,ProyectoEntrada p)
        {
            ValidarProyecto(p);
            const string sql = @"UPDATE dbo.Proyectos SET Nombre=@N,Descripcion=@D,FechaInicio=@Inicio,
                        FechaFinEstimada=@Fin,IdEstado=@Estado,IdResponsable=@Resp WHERE Id=@Id";
            using(var cn=db.CrearConexion()) using(var cmd=new SqlCommand(sql,cn))
            { ParamProyecto(cmd,p);Param(cmd,"@Id",SqlDbType.Int,id);cn.Open();return cmd.ExecuteNonQuery()>0; }
        }

        public bool CerrarProyecto(int id)
        {
            const string sql = @"UPDATE dbo.Proyectos SET IdEstado =
                (SELECT Id FROM dbo.Estados WHERE Nombre=N'Cerrado' AND EntidadAplicacion=N'Proyecto')
                WHERE Id=@Id";
            using(var cn=db.CrearConexion()) using(var cmd=new SqlCommand(sql,cn))
            { Param(cmd,"@Id",SqlDbType.Int,id); cn.Open();return cmd.ExecuteNonQuery()>0; }
        }

        public List<TareaVista> Tareas(int? id,int? proyectoId,int usuarioId,bool admin)
        {
            var lista=new List<TareaVista>();
            const string sql=@"SELECT t.Id,t.IdProyecto,p.Nombre Proyecto,t.Titulo,t.Descripcion,
                 t.IdAsignado,u.Nombre Asignado,t.IdEstado,e.Nombre Estado,t.IdPrioridad,
                 pr.Nombre Prioridad,t.FechaCreacion,t.FechaVencimiento
                FROM dbo.Tareas t JOIN dbo.Proyectos p ON p.Id=t.IdProyecto
                LEFT JOIN dbo.Usuarios u ON u.Id=t.IdAsignado
                JOIN dbo.Estados e ON e.Id=t.IdEstado
                JOIN dbo.Prioridades pr ON pr.Id=t.IdPrioridad
                WHERE (@Id IS NULL OR t.Id=@Id) AND (@Proyecto IS NULL OR t.IdProyecto=@Proyecto)
                AND (@Admin=1 OR t.IdAsignado=@Usuario OR p.IdResponsable=@Usuario)
                ORDER BY t.Id DESC";
            using(var cn=db.CrearConexion()) using(var cmd=new SqlCommand(sql,cn))
            {
                Param(cmd,"@Id",SqlDbType.Int,id.HasValue ? (object)id.Value : DBNull.Value);
                Param(cmd,"@Proyecto",SqlDbType.Int,proyectoId.HasValue ? (object)proyectoId.Value : DBNull.Value);
                Param(cmd,"@Admin",SqlDbType.Bit,admin);Param(cmd,"@Usuario",SqlDbType.Int,usuarioId);
                cn.Open();using(var r=cmd.ExecuteReader())while(r.Read())lista.Add(TareaDe(r));
            }
            return lista;
        }

        private void ValidarTarea(TareaEntrada t,int usuarioId,bool admin)
        {
            if(t==null||string.IsNullOrWhiteSpace(t.Titulo)) throw new ArgumentException("Título obligatorio.");
            if(!Existe("SELECT COUNT(*) FROM dbo.Proyectos WHERE Id=@I",c=>Param(c,"@I",SqlDbType.Int,t.IdProyecto)))
                throw new ArgumentException("Proyecto no existe.");
            if(!Existe("SELECT COUNT(*) FROM dbo.Estados WHERE Id=@I AND EntidadAplicacion=N'Tarea'",c=>Param(c,"@I",SqlDbType.Int,t.IdEstado)))
                throw new ArgumentException("Estado de tarea no válido.");
            if(!Existe("SELECT COUNT(*) FROM dbo.Prioridades WHERE Id=@I",c=>Param(c,"@I",SqlDbType.Int,t.IdPrioridad)))
                throw new ArgumentException("Prioridad no válida.");
            if(t.IdAsignado.HasValue && !Existe("SELECT COUNT(*) FROM dbo.Usuarios WHERE Id=@I AND Activo=1",c=>Param(c,"@I",SqlDbType.Int,t.IdAsignado.Value)))
                throw new ArgumentException("Asignado no válido o inactivo.");
            if(!admin)
            {
                if(t.IdAsignado!=usuarioId) throw new UnauthorizedAccessException();
                if(!Existe(@"SELECT COUNT(*) FROM dbo.Proyectos p WHERE p.Id=@P AND
                              (p.IdResponsable=@U OR EXISTS(SELECT 1 FROM dbo.Tareas x
                               WHERE x.IdProyecto=p.Id AND x.IdAsignado=@U))",
                    c=>{Param(c,"@P",SqlDbType.Int,t.IdProyecto);Param(c,"@U",SqlDbType.Int,usuarioId);}))
                    throw new UnauthorizedAccessException();
            }
        }

        private void ParamTarea(SqlCommand cmd,TareaEntrada t)
        {
            Param(cmd,"@Proyecto",SqlDbType.Int,t.IdProyecto);
            Param(cmd,"@Titulo",SqlDbType.NVarChar,t.Titulo.Trim());
            Param(cmd,"@Descripcion",SqlDbType.NVarChar,t.Descripcion == null ? null : t.Descripcion.Trim());
            Param(cmd,"@Asignado",SqlDbType.Int,t.IdAsignado.HasValue ? (object)t.IdAsignado.Value : DBNull.Value);
            Param(cmd,"@Estado",SqlDbType.Int,t.IdEstado);Param(cmd,"@Prioridad",SqlDbType.Int,t.IdPrioridad);
            Param(cmd,"@Vence",SqlDbType.Date,t.FechaVencimiento.HasValue ? (object)t.FechaVencimiento.Value.Date : DBNull.Value);
        }

        public int CrearTarea(TareaEntrada t,int usuarioId,bool admin)
        {
            if(!admin)throw new UnauthorizedAccessException();
            ValidarTarea(t,usuarioId,admin);
            const string sql=@"INSERT INTO dbo.Tareas(IdProyecto,Titulo,Descripcion,IdAsignado,IdEstado,IdPrioridad,FechaVencimiento)
                    VALUES(@Proyecto,@Titulo,@Descripcion,@Asignado,@Estado,@Prioridad,@Vence);
                    SELECT CAST(SCOPE_IDENTITY() AS INT)";
            using(var cn=db.CrearConexion())using(var cmd=new SqlCommand(sql,cn))
            {ParamTarea(cmd,t);cn.Open();return Convert.ToInt32(cmd.ExecuteScalar());}
        }

        // SOLO_ESTADO_PRIORIDAD_USUARIO: el Usuario no modifica datos de administracion.
        public bool ActualizarTarea(int id,TareaEntrada t,int usuarioId,bool admin)
        {
            var actual=Tareas(id,null,usuarioId,admin).FirstOrDefault();
            if(actual==null)return false;
            if(t==null)throw new ArgumentException("Datos de tarea invalidos.");
            if(!admin)
            {
                // Solo se permite editar tareas asignadas directamente al usuario.
                if(actual.IdAsignado!=usuarioId)throw new UnauthorizedAccessException();
                // No confiar en campos ocultos ni en clientes que consuman la API directamente.
                if(t.IdProyecto!=actual.IdProyecto ||
                   !string.Equals(t.Titulo,actual.Titulo,StringComparison.Ordinal) ||
                   !string.Equals(t.Descripcion??"",actual.Descripcion??"",StringComparison.Ordinal) ||
                   t.IdAsignado!=actual.IdAsignado ||
                   t.FechaVencimiento.HasValue!=actual.FechaVencimiento.HasValue ||
                   (t.FechaVencimiento.HasValue &&
                    t.FechaVencimiento.Value.Date!=actual.FechaVencimiento.Value.Date))
                    throw new UnauthorizedAccessException();
                if(!Existe("SELECT COUNT(*) FROM dbo.Estados WHERE Id=@I AND EntidadAplicacion=N'Tarea'",
                    c=>Param(c,"@I",SqlDbType.Int,t.IdEstado)))
                    throw new ArgumentException("Estado de tarea no valido.");
                if(!Existe("SELECT COUNT(*) FROM dbo.Prioridades WHERE Id=@I",
                    c=>Param(c,"@I",SqlDbType.Int,t.IdPrioridad)))
                    throw new ArgumentException("Prioridad no valida.");
                const string soloEstados=@"UPDATE dbo.Tareas
                    SET IdEstado=@Estado,IdPrioridad=@Prioridad
                    WHERE Id=@Id AND IdAsignado=@Usuario";
                using(var cn=db.CrearConexion())using(var cmd=new SqlCommand(soloEstados,cn))
                {
                    Param(cmd,"@Id",SqlDbType.Int,id);
                    Param(cmd,"@Usuario",SqlDbType.Int,usuarioId);
                    Param(cmd,"@Estado",SqlDbType.Int,t.IdEstado);
                    Param(cmd,"@Prioridad",SqlDbType.Int,t.IdPrioridad);
                    cn.Open();return cmd.ExecuteNonQuery()>0;
                }
            }
            ValidarTarea(t,usuarioId,true);
            const string sql=@"UPDATE dbo.Tareas SET IdProyecto=@Proyecto,Titulo=@Titulo,Descripcion=@Descripcion,
                       IdAsignado=@Asignado,IdEstado=@Estado,IdPrioridad=@Prioridad,FechaVencimiento=@Vence
                       WHERE Id=@Id";
            using(var cn=db.CrearConexion())using(var cmd=new SqlCommand(sql,cn))
            {ParamTarea(cmd,t);Param(cmd,"@Id",SqlDbType.Int,id);cn.Open();return cmd.ExecuteNonQuery()>0;}
        }

        public bool EliminarTarea(int id,int usuarioId,bool admin)
        {
            if(!admin)throw new UnauthorizedAccessException();
            if(!Tareas(id,null,usuarioId,admin).Any())return false;
            using(var cn=db.CrearConexion())using(var cmd=new SqlCommand("DELETE FROM dbo.Tareas WHERE Id=@Id",cn))
            {Param(cmd,"@Id",SqlDbType.Int,id);cn.Open();return cmd.ExecuteNonQuery()>0;}
        }
        public IndicadoresVista Indicadores(int usuarioId,bool admin)
        {
            var r=new IndicadoresVista{TareasPorEstado=new Dictionary<string,int>()};
            const string activos=@"SELECT COUNT(*) FROM dbo.Proyectos p JOIN dbo.Estados e ON e.Id=p.IdEstado
                              WHERE e.Nombre=N'Activo' AND e.EntidadAplicacion=N'Proyecto'
                              AND (@Admin=1 OR p.IdResponsable=@Usuario OR EXISTS
                               (SELECT 1 FROM dbo.Tareas t WHERE t.IdProyecto=p.Id AND t.IdAsignado=@Usuario))";
            r.ProyectosActivos=EscalarInt(activos,c=>{Param(c,"@Admin",SqlDbType.Bit,admin);Param(c,"@Usuario",SqlDbType.Int,usuarioId);});
            r.TareasAsignadas=EscalarInt("SELECT COUNT(*) FROM dbo.Tareas WHERE IdAsignado=@U",c=>Param(c,"@U",SqlDbType.Int,usuarioId));
            const string estados=@"SELECT e.Nombre,COUNT(t.Id) Cantidad FROM dbo.Estados e
                   LEFT JOIN dbo.Tareas t ON t.IdEstado=e.Id AND (@Admin=1 OR t.IdAsignado=@Usuario)
                   WHERE e.EntidadAplicacion=N'Tarea' GROUP BY e.Nombre ORDER BY e.Nombre";
            using(var cn=db.CrearConexion())using(var cmd=new SqlCommand(estados,cn))
            {
                Param(cmd,"@Admin",SqlDbType.Bit,admin);Param(cmd,"@Usuario",SqlDbType.Int,usuarioId);
                cn.Open();using(var lector=cmd.ExecuteReader())while(lector.Read())
                    r.TareasPorEstado.Add(lector.GetString(0),lector.GetInt32(1));
            }
            return r;
        }

        public List<CatalogoVista> Catalogo(string tipo)
        {
            string tabla;
            string condicion="";
            if(tipo=="roles")tabla="dbo.Roles";
            else if(tipo=="prioridades")tabla="dbo.Prioridades";
            else if(tipo=="estados-proyecto"){tabla="dbo.Estados";condicion=" WHERE EntidadAplicacion=N'Proyecto'";}
            else if(tipo=="estados-tarea"){tabla="dbo.Estados";condicion=" WHERE EntidadAplicacion=N'Tarea'";}
            else throw new ArgumentException("Catálogo desconocido.");
            var lista=new List<CatalogoVista>();
            using(var cn=db.CrearConexion())using(var cmd=new SqlCommand("SELECT Id,Nombre FROM "+tabla+condicion+" ORDER BY Id",cn))
            {
                cn.Open();using(var r=cmd.ExecuteReader())while(r.Read())lista.Add(new CatalogoVista{Id=r.GetInt32(0),Nombre=r.GetString(1)});
            }
            return lista;
        }
    }
}
