using Api.Models;
using Api.Repositories;
using System;
using System.Web.Mvc;
using System.Web.Security;

namespace Api.Controllers
{
    public class AuthController : Controller
    {
        // =============================================
        // GET: /Auth/Login
        // =============================================
        [HttpGet]
        public ActionResult Login()
        {
            if (Session["UsuarioId"] != null)
                return RedirectToAction("Crear", "Solicitud");

            return View();
        }

        // =============================================
        // POST: /Auth/Login
        // =============================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var usuario = UsuarioRepository.Autenticar(model.Correo, model.Contrasena);

            if (usuario == null)
            {
                ModelState.AddModelError("", "Correo o contraseña incorrectos, o usuario inactivo.");
                return View(model);
            }

            if (usuario.RolNombre.Equals("Usuario", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrEmpty(usuario.Correo) ||
                    !usuario.Correo.EndsWith("@alumnos.santotomas.cl", StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError("", "Acceso denegado. Los alumnos solo pueden ingresar con correo @alumnos.santotomas.cl.");
                    return View(model);
                }
            }

            Session["UsuarioId"] = usuario.Id;
            Session["UsuarioNombre"] = usuario.NombreCompleto;
            Session["UsuarioCorreo"] = usuario.Correo;
            Session["UsuarioRol"] = usuario.RolNombre;

            return RedirectToAction("Crear", "Solicitud");
        }

        // =============================================
        // GET: /Auth/Register
        // =============================================
        [HttpGet]
        public ActionResult Register()
        {
            if (Session["UsuarioId"] != null)
                return RedirectToAction("Crear", "Solicitud");

            return View();
        }

        // =============================================
        // POST: /Auth/Register
        // =============================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // 1. VALIDACIÓN DE CORREO: Obligar dominio institucional
            if (string.IsNullOrEmpty(model.Correo) ||
                !model.Correo.EndsWith("@alumnos.santotomas.cl", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("", "Solo se permite el registro de alumnos con correo institucional (@alumnos.santotomas.cl).");
                return View(model);
            }

            // 2. Verificar si el correo ya existe
            if (UsuarioRepository.ExisteCorreo(model.Correo))
            {
                ModelState.AddModelError("", "El correo electrónico ya se encuentra registrado.");
                return View(model);
            }

            // 3. Crear el objeto de usuario (RolId = 3 es Alumno)
            var nuevoUsuario = new Usuario
            {
                RolId = 3,
                NombreCompleto = model.NombreCompleto,
                NombreUsuario = model.NombreUsuario,
                Correo = model.Correo,
                Estado = true
            };

            // 4. Guardar en la Base de Datos pasando el usuario y la contraseña plana (tu repositorio se encarga del Hash)
            bool creado = UsuarioRepository.Crear(nuevoUsuario, model.Contrasena);

            if (!creado)
            {
                ModelState.AddModelError("", "Ocurrió un error al procesar el registro. Inténtalo de nuevo.");
                return View(model);
            }

            // 5. Iniciar sesión automáticamente
            Session["UsuarioId"] = nuevoUsuario.Id;
            Session["UsuarioNombre"] = nuevoUsuario.NombreCompleto;
            Session["UsuarioCorreo"] = nuevoUsuario.Correo;
            Session["UsuarioRol"] = "Usuario";

            return RedirectToAction("Crear", "Solicitud");
        }

        // =============================================
        // GET: /Auth/Logout
        // =============================================
        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            FormsAuthentication.SignOut();
            return RedirectToAction("Login", "Auth");
        }
    }
}