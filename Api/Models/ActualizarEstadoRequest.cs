using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace Api.Models
{
    /*Este modelo lo utilizamos para realizar el cambio de estado
     con la API*/
    public class ActualizarEstadoRequest
    {
        [Required(ErrorMessage = "El estado es obligatorio")]
        public string Estado { get; set; }
    }
}