using Api.Models;
using Api.Repositories;
using System.Web.Mvc;

namespace Api.Controllers
{
    public class PerfilController : Controller
    {
        private int? UsuarioIdSesion =>
            Session["UsuarioId"] != null ? (int?)Session["UsuarioId"] : null;

        private ActionResult Guard()
        {
            if (UsuarioIdSesion == null)
                return RedirectToAction("Login", "Auth");
            return null;
        }

        // GET /Perfil
        [HttpGet]
        public ActionResult Index()
        {
            var r = Guard(); if (r != null) return r;

            var u = UsuarioRepository.ObtenerPorId(UsuarioIdSesion.Value);
            if (u == null) return RedirectToAction("Logout", "Auth");

            var vm = new PerfilViewModel
            {
                Id             = u.Id,
                NombreCompleto = u.NombreCompleto,
                NombreUsuario  = u.NombreUsuario,
                Correo         = u.Correo,
                RolNombre      = u.RolNombre
            };
            return View(vm);
        }

        // POST /Perfil
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Index(PerfilViewModel model)
        {
            var r = Guard(); if (r != null) return r;
            if (!ModelState.IsValid) return View(model);

            bool ok = UsuarioRepository.ActualizarPerfil(
                UsuarioIdSesion.Value,
                model.NombreCompleto,
                model.NombreUsuario,
                model.Correo);

            if (ok)
            {
                Session["UsuarioNombre"]  = model.NombreCompleto;
                Session["UsuarioCorreo"]  = model.Correo;
                Session["UsuarioUsuario"] = model.NombreUsuario;
                TempData["Exito"] = "Perfil actualizado correctamente.";
            }
            else
            {
                TempData["Error"] = "No se pudo actualizar el perfil.";
            }
            return RedirectToAction("Index");
        }

        // GET /Perfil/CambiarContrasena
        [HttpGet]
        public ActionResult CambiarContrasena()
        {
            var r = Guard(); if (r != null) return r;
            return View(new CambioContrasenaViewModel());
        }

        // POST /Perfil/CambiarContrasena
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult CambiarContrasena(CambioContrasenaViewModel model)
        {
            var r = Guard(); if (r != null) return r;
            if (!ModelState.IsValid) return View(model);

            bool ok = UsuarioRepository.CambiarContrasena(
                UsuarioIdSesion.Value,
                model.ContrasenaActual,
                model.NuevaContrasena);

            if (ok)
            {
                TempData["Exito"] = "Contraseña cambiada correctamente.";
                return RedirectToAction("Index");
            }

            ModelState.AddModelError("ContrasenaActual", "La contraseña actual no es correcta.");
            return View(model);
        }
    }
}
