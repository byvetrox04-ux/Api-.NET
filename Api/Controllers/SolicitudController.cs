using System.Web.Mvc;

namespace Api.Controllers
{
    public class SolicitudController : Controller
    {
        // GET /Solicitud/Crear
        public ActionResult Crear()
        {
            // Redirigir al login si no hay sesión activa
            if (Session["UsuarioId"] == null)
                return RedirectToAction("Login", "Auth");

            // Pasar datos del usuario a la vista para autocompletar
            ViewBag.UsuarioNombre = Session["UsuarioNombre"]?.ToString();
            ViewBag.UsuarioCorreo = Session["UsuarioCorreo"]?.ToString();

            return View();
        }
    }
}
