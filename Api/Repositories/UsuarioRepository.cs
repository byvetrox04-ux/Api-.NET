using Api.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;

namespace Api.Repositories
{
    public static class UsuarioRepository
    {
        private static readonly string _conn =
            ConfigurationManager.ConnectionStrings["SoporteTIConnection"].ConnectionString;

        // ── Hash SHA-256 ─────────────────────────────────────
        public static string HashSHA256(string texto)
        {
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(texto));
                var sb = new StringBuilder();
                foreach (byte b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        // ── Autenticar ───────────────────────────────────────
        public static Usuario Autenticar(string correo, string contrasena)
        {
            string hash = HashSHA256(contrasena);

            using (var con = new SqlConnection(_conn))
            {
                string sql = @"
                    SELECT u.Id, u.NombreCompleto, u.NombreUsuario, u.Correo,
                           u.RolId, r.NombreRol, u.Estado
                    FROM Usuarios u
                    INNER JOIN Roles r ON r.Id = u.RolId
                    WHERE u.Correo    = @Correo
                      AND u.ClaveHash = @Hash
                      AND u.Estado    = 1";

                var cmd = new SqlCommand(sql, con);
                cmd.Parameters.Add("@Correo", SqlDbType.NVarChar, 100).Value = correo;
                cmd.Parameters.Add("@Hash", SqlDbType.NVarChar, 255).Value = hash;

                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                        return MapearUsuario(r);
                }
            }
            return null;
        }

        // ── Obtener por ID ───────────────────────────────────
        public static Usuario ObtenerPorId(int id)
        {
            using (var con = new SqlConnection(_conn))
            {
                string sql = @"
                    SELECT u.Id, u.NombreCompleto, u.NombreUsuario, u.Correo,
                           u.RolId, r.NombreRol, u.Estado
                    FROM Usuarios u
                    INNER JOIN Roles r ON r.Id = u.RolId
                    WHERE u.Id = @Id";

                var cmd = new SqlCommand(sql, con);
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read()) return MapearUsuario(r);
                }
            }
            return null;
        }

        // ── Listar todos ─────────────────────────────────────
        public static List<Usuario> ObtenerTodos()
        {
            var lista = new List<Usuario>();

            using (var con = new SqlConnection(_conn))
            {
                string sql = @"
                    SELECT u.Id, u.NombreCompleto, u.NombreUsuario, u.Correo,
                           u.RolId, r.NombreRol, u.Estado
                    FROM Usuarios u
                    INNER JOIN Roles r ON r.Id = u.RolId
                    ORDER BY u.Id";

                var cmd = new SqlCommand(sql, con);
                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read()) lista.Add(MapearUsuario(r));
                }
            }
            return lista;
        }

        // ── Actualizar perfil ────────────────────────────────
        public static bool ActualizarPerfil(int id, string nombreCompleto,
                                            string nombreUsuario, string correo)
        {
            using (var con = new SqlConnection(_conn))
            {
                string sql = @"
                    UPDATE Usuarios
                    SET NombreCompleto = @Nombre,
                        NombreUsuario  = @NomUsr,
                        Correo         = @Correo
                    WHERE Id = @Id";

                var cmd = new SqlCommand(sql, con);
                cmd.Parameters.Add("@Nombre", SqlDbType.NVarChar, 100).Value = nombreCompleto;
                cmd.Parameters.Add("@NomUsr", SqlDbType.NVarChar, 50).Value = nombreUsuario;
                cmd.Parameters.Add("@Correo", SqlDbType.NVarChar, 100).Value = correo;
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // ── Cambiar contraseña ───────────────────────────────
        public static bool CambiarContrasena(int id, string claveActual, string nuevaClave)
        {
            string hashActual = HashSHA256(claveActual);

            using (var con = new SqlConnection(_conn))
            {
                // Verificar clave actual
                var ver = new SqlCommand(
                    "SELECT COUNT(1) FROM Usuarios WHERE Id=@Id AND ClaveHash=@Hash", con);
                ver.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                ver.Parameters.Add("@Hash", SqlDbType.NVarChar, 255).Value = hashActual;
                con.Open();
                if (Convert.ToInt32(ver.ExecuteScalar()) == 0) return false;
            }

            using (var con = new SqlConnection(_conn))
            {
                var cmd = new SqlCommand(
                    "UPDATE Usuarios SET ClaveHash=@Hash WHERE Id=@Id", con);
                cmd.Parameters.Add("@Hash", SqlDbType.NVarChar, 255).Value = HashSHA256(nuevaClave);
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // ── Cambiar estado activo/inactivo ───────────────────
        public static bool CambiarEstado(int id, bool estado)
        {
            using (var con = new SqlConnection(_conn))
            {
                var cmd = new SqlCommand(
                    "UPDATE Usuarios SET Estado=@Estado WHERE Id=@Id", con);
                cmd.Parameters.Add("@Estado", SqlDbType.Bit).Value = estado;
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // ── NUEVO: Verificar si ya existe el correo ──────────
        public static bool ExisteCorreo(string correo)
        {
            using (var con = new SqlConnection(_conn))
            {
                string sql = "SELECT COUNT(1) FROM Usuarios WHERE Correo = @Correo";
                var cmd = new SqlCommand(sql, con);
                cmd.Parameters.Add("@Correo", SqlDbType.NVarChar, 100).Value = correo;

                con.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // ── NUEVO: Insertar un usuario real en la base de datos ─
        public static bool Crear(Usuario usuario, string contrasenaPlana)
        {
            // Encriptamos la clave usando el método nativo de esta clase
            string hash = HashSHA256(contrasenaPlana);

            using (var con = new SqlConnection(_conn))
            {
                string sql = @"
                    INSERT INTO Usuarios (RolId, NombreCompleto, NombreUsuario, Correo, ClaveHash, Estado)
                    VALUES (@RolId, @NombreCompleto, @NombreUsuario, @Correo, @ClaveHash, @Estado);
                    SELECT SCOPE_IDENTITY();"; // Permite capturar el ID autogenerado por SQL Server

                var cmd = new SqlCommand(sql, con);
                cmd.Parameters.Add("@RolId", SqlDbType.Int).Value = usuario.RolId;
                cmd.Parameters.Add("@NombreCompleto", SqlDbType.NVarChar, 100).Value = usuario.NombreCompleto;
                cmd.Parameters.Add("@NombreUsuario", SqlDbType.NVarChar, 50).Value = usuario.NombreUsuario;
                cmd.Parameters.Add("@Correo", SqlDbType.NVarChar, 100).Value = usuario.Correo;
                cmd.Parameters.Add("@ClaveHash", SqlDbType.NVarChar, 255).Value = hash;
                cmd.Parameters.Add("@Estado", SqlDbType.Bit).Value = usuario.Estado;

                con.Open();
                var idGenerado = cmd.ExecuteScalar();
                if (idGenerado != null && idGenerado != DBNull.Value)
                {
                    usuario.Id = Convert.ToInt32(idGenerado);
                    return true;
                }
            }
            return false;
        }

        // ── Mapper privado ───────────────────────────────────
        private static Usuario MapearUsuario(SqlDataReader r)
        {
            return new Usuario
            {
                Id = Convert.ToInt32(r["Id"]),
                NombreCompleto = r["NombreCompleto"].ToString(),
                NombreUsuario = r["NombreUsuario"].ToString(),
                Correo = r["Correo"].ToString(),
                RolId = Convert.ToInt32(r["RolId"]),
                RolNombre = r["NombreRol"].ToString(),
                Estado = Convert.ToBoolean(r["Estado"])
            };
        }
    }
}