using Api.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace Api.Repositories
{
    public static class SolicitudSoporteRepository
    {
        private static readonly string _conn =
            ConfigurationManager.ConnectionStrings["SoporteTIConnection"].ConnectionString;

        // Listar todas
        public static List<SolicitudSoporte> ObtenerTodas()
        {
            var lista = new List<SolicitudSoporte>();

            using (var con = new SqlConnection(_conn))
            {
                string sql = @"
                    SELECT s.Id,
                           s.UsuarioId,
                           u.NombreCompleto,
                           u.Correo,
                           s.AreaSolicitanteId,
                           a.NombreArea        AS AreaSolicitante,
                           s.TipoProblemaId,
                           t.NombreTipoProblema AS TipoProblema,
                           s.Descripcion,
                           s.PrioridadId,
                           p.NombrePrioridad   AS Prioridad,
                           s.EstadoSolicitudId,
                           e.NombreEstado      AS Estado,
                           s.FechaSolicitud,
                           s.FechaRegistro
                    FROM SolicitudesSoporte s
                    INNER JOIN Usuarios          u ON u.Id = s.UsuarioId
                    INNER JOIN AreasSolicitantes a ON a.Id = s.AreaSolicitanteId
                    INNER JOIN TiposProblema     t ON t.Id = s.TipoProblemaId
                    INNER JOIN Prioridades       p ON p.Id = s.PrioridadId
                    INNER JOIN EstadosSolicitud  e ON e.Id = s.EstadoSolicitudId
                    ORDER BY s.Id DESC";

                var cmd = new SqlCommand(sql, con);
                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read()) lista.Add(Mapear(r));
                }
            }
            return lista;
        }

        // Obtener por ID
        public static SolicitudSoporte ObtenerPorId(int id)
        {
            using (var con = new SqlConnection(_conn))
            {
                string sql = @"
                    SELECT s.Id,
                           s.UsuarioId,
                           u.NombreCompleto,
                           u.Correo,
                           s.AreaSolicitanteId,
                           a.NombreArea        AS AreaSolicitante,
                           s.TipoProblemaId,
                           t.NombreTipoProblema AS TipoProblema,
                           s.Descripcion,
                           s.PrioridadId,
                           p.NombrePrioridad   AS Prioridad,
                           s.EstadoSolicitudId,
                           e.NombreEstado      AS Estado,
                           s.FechaSolicitud,
                           s.FechaRegistro
                    FROM SolicitudesSoporte s
                    INNER JOIN Usuarios          u ON u.Id = s.UsuarioId
                    INNER JOIN AreasSolicitantes a ON a.Id = s.AreaSolicitanteId
                    INNER JOIN TiposProblema     t ON t.Id = s.TipoProblemaId
                    INNER JOIN Prioridades       p ON p.Id = s.PrioridadId
                    INNER JOIN EstadosSolicitud  e ON e.Id = s.EstadoSolicitudId
                    WHERE s.Id = @Id";

                var cmd = new SqlCommand(sql, con);
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read()) return Mapear(r);
                }
            }
            return null;
        }

        // Agregar nueva solicitud — conexiones separadas para cada consulta
        public static SolicitudSoporte Agregar(SolicitudSoporte s)
        {
            // Resolver IDs con conexiones independientes
            int areaId = ObtenerIdPorNombre("AreasSolicitantes", "NombreArea", s.AreaSolicitante);
            int tipoId = ObtenerIdPorNombre("TiposProblema", "NombreTipoProblema", s.TipoProblema);
            int prioridadId = ObtenerIdPorNombre("Prioridades", "NombrePrioridad", s.Prioridad);
            int estadoId = 1; // siempre "Pendiente" al crear

            using (var con = new SqlConnection(_conn))
            {
                string sql = @"
                    INSERT INTO SolicitudesSoporte
                        (UsuarioId, AreaSolicitanteId, TipoProblemaId,
                         PrioridadId, EstadoSolicitudId, Descripcion,
                         FechaSolicitud, FechaRegistro)
                    OUTPUT INSERTED.Id
                    VALUES
                        (@UsuarioId, @AreaId, @TipoId,
                         @PrioridadId, @EstadoId, @Descripcion,
                         @FechaSolicitud, GETDATE())";

                var cmd = new SqlCommand(sql, con);
                cmd.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = s.UsuarioId > 0 ? (object)s.UsuarioId : DBNull.Value;
                cmd.Parameters.Add("@AreaId", SqlDbType.Int).Value = areaId;
                cmd.Parameters.Add("@TipoId", SqlDbType.Int).Value = tipoId;
                cmd.Parameters.Add("@PrioridadId", SqlDbType.Int).Value = prioridadId;
                cmd.Parameters.Add("@EstadoId", SqlDbType.Int).Value = estadoId;
                cmd.Parameters.Add("@Descripcion", SqlDbType.NVarChar, 500).Value = s.Descripcion;
                cmd.Parameters.Add("@FechaSolicitud", SqlDbType.Date).Value = s.FechaSolicitud;

                con.Open();
                s.Id = Convert.ToInt32(cmd.ExecuteScalar());
                s.Estado = "Pendiente";
                s.FechaRegistro = DateTime.Now;
            }
            return s;
        }

        // Actualizar estado
        public static bool ActualizarEstado(int id, string nuevoEstado)
        {
            int estadoId = ObtenerIdPorNombre("EstadosSolicitud", "NombreEstado", nuevoEstado);
            if (estadoId == 0) return false;

            using (var con = new SqlConnection(_conn))
            {
                var cmd = new SqlCommand(
                    "UPDATE SolicitudesSoporte SET EstadoSolicitudId=@EstadoId WHERE Id=@Id", con);
                cmd.Parameters.Add("@EstadoId", SqlDbType.Int).Value = estadoId;
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // Eliminar
        public static bool Eliminar(int id)
        {
            using (var con = new SqlConnection(_conn))
            {
                var cmd = new SqlCommand(
                    "DELETE FROM SolicitudesSoporte WHERE Id=@Id", con);
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // Helper: conexion propia por cada llamada
        private static int ObtenerIdPorNombre(string tabla, string columna, string valor)
        {
            using (var con = new SqlConnection(_conn))
            {
                var cmd = new SqlCommand(
                    $"SELECT Id FROM {tabla} WHERE {columna} = @Valor", con);
                cmd.Parameters.Add("@Valor", SqlDbType.NVarChar, 100).Value = valor ?? "";
                con.Open();
                var result = cmd.ExecuteScalar();
                return result != null ? Convert.ToInt32(result) : 0;
            }
        }

        // Mapper
        private static SolicitudSoporte Mapear(SqlDataReader r)
        {
            return new SolicitudSoporte
            {
                Id = Convert.ToInt32(r["Id"]),
                UsuarioId = Convert.ToInt32(r["UsuarioId"]),
                NombreCompleto = r["NombreCompleto"].ToString(),
                Correo = r["Correo"].ToString(),
                AreaSolicitante = r["AreaSolicitante"].ToString(),
                TipoProblema = r["TipoProblema"].ToString(),
                Descripcion = r["Descripcion"].ToString(),
                Prioridad = r["Prioridad"].ToString(),
                Estado = r["Estado"].ToString(),
                FechaSolicitud = Convert.ToDateTime(r["FechaSolicitud"]),
                FechaRegistro = Convert.ToDateTime(r["FechaRegistro"])
            };
        }
    }
}