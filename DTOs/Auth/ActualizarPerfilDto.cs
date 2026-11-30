using System.ComponentModel.DataAnnotations;

namespace Warmth_API.DTOs.Auth;

// Sin Email: el correo no se puede cambiar (Guía §3.1)
public class ActualizarPerfilDto
{
  [MaxLength(100, ErrorMessage = "El nombre no puede exceder 100 caracteres.")]
  public string Nombre { get; set; } = string.Empty;

  [MaxLength(100, ErrorMessage = "Los apellidos no pueden exceder 100 caracteres.")]
  public string Apellidos { get; set; } = string.Empty;

  // Sin MaxLength aquí para que AuthService devuelva "El teléfono debe tener 10 dígitos."
  public string Telefono { get; set; } = string.Empty;
}
