using System.ComponentModel.DataAnnotations;

namespace Warmth_API.DTOs.Auth;

// Sin Rol ni Activo: la API los asigna (Seguridad §1.5)
public class RegistroDto
{
  [MaxLength(100, ErrorMessage = "El nombre no puede exceder 100 caracteres.")]
  public string Nombre { get; set; } = string.Empty;

  [MaxLength(100, ErrorMessage = "Los apellidos no pueden exceder 100 caracteres.")]
  public string Apellidos { get; set; } = string.Empty;

  [MaxLength(150, ErrorMessage = "El correo no puede exceder 150 caracteres.")]
  public string Email { get; set; } = string.Empty;

  // Sin MaxLength aquí para que AuthService devuelva "El teléfono debe tener 10 dígitos."
  public string Telefono { get; set; } = string.Empty;

  public string Password { get; set; } = string.Empty; // La longitud (8-64) la valida AuthService con la regex
  public string ConfirmarPassword { get; set; } = string.Empty;
}
