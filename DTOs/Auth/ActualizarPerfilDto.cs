using System.ComponentModel.DataAnnotations;

namespace Warmth_API.DTOs.Auth;

// Sin Email: el correo no se puede cambiar (Guía §3.1)
public class ActualizarPerfilDto
{
  [MaxLength(100)] public string Nombre {get; set;} = string.Empty;
  [MaxLength(100)] public string Apellidos {get; set;} = string.Empty;
  [MaxLength(10)] public string Telefono {get; set;} = string.Empty;
}
