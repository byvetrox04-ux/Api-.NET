using Api.Repositories;
using System.Web.Mvc;

namespace Api.Controllers
{
    public class UsuariosController : Controller
    {
        // Guard: solo Administrador
        private ActionResult VerificarAdmin()
        {
            if (Session["UsuarioId"] == null)
                return RedirectToAction("Login", "Auth");

            if (Session["UsuarioRol"]?.ToString() != "Administrador")
            {
                TempData["Error"] = "Acceso denegado: se requiere rol Administrador.";
                return RedirectToAction("Crear", "Solicitud");
            }
            return null;
        }

        // GET /Usuarios
        [HttpGet]
        public ActionResult Index()
        {
            var redir = VerificarAdmin();
            if (redir != null) return redir;

            var usuarios = UsuarioRepository.ObtenerTodos();
            return View(usuarios);
        }

        // POST /Usuarios/CambiarEstado/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CambiarEstado(int id, bool activo)
        {
            var redir = VerificarAdmin();
            if (redir != null) return redir;

            // Evitar desactivarse a sí mismo
            if ((int)Session["UsuarioId"] == id)
            {
                TempData["Error"] = "No puede desactivar su propia cuenta.";
                return RedirectToAction("Index");
            }

            UsuarioRepository.CambiarEstado(id, activo);
            TempData["Exito"] = activo
                ? "Usuario activado correctamente."
                : "Usuario desactivado correctamente.";

            return RedirectToAction("Index");
        }
    }
}
