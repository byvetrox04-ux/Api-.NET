using System;
using System.ComponentModel.DataAnnotations;

namespace Api.Models
{
    public class SolicitudSoporte
    {
        public SolicitudSoporte()
        {
            Estado        = "Pendiente";
            FechaRegistro = DateTime.Now;
        }

        public int Id { get; set; }

        // FK al usuario autenticado (se inyecta desde el controller/API)
        public int UsuarioId { get; set; }

        // Campos de visualización (se llenan con JOINs al leer)
        public string NombreCompleto { get; set; }
        public string Correo { get; set; }

        [Required(ErrorMessage = "El área solicitante es obligatoria.")]
        public string AreaSolicitante { get; set; }

        [Required(ErrorMessage = "El tipo de problema es obligatorio.")]
        public string TipoProblema { get; set; }

        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [MinLength(10, ErrorMessage = "La descripción debe tener al menos 10 caracteres.")]
        [MaxLength(500)]
        public string Descripcion { get; set; }

        [Required(ErrorMessage = "La prioridad es obligatoria.")]
        public string Prioridad { get; set; }

        [Required(ErrorMessage = "La fecha de solicitud es obligatoria.")]
        public DateTime FechaSolicitud { get; set; }

        public string Estado { get; set; }
        public DateTime FechaRegistro { get; set; }
    }
}
