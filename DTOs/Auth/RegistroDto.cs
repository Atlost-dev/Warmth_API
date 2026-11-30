using System.ComponentModel.DataAnnotations;

namespace Warmth_API.DTOs.Auth;

// Sin Rol ni Activo: la API los asigna (Seguridad §1.5)
public class RegistroDto
{
  [MaxLength(100)] public string Nombre {get; set;} = string.Empty;
  [MaxLength(100)] public string Apellidos {get; set;} = string.Empty;
  [MaxLength(150)] public string Email {get; set;} = string.Empty;
  [MaxLength(10)] public string Telefono {get; set;} = string.Empty;
  public string Password {get; set;} = string.Empty; // La longitud (8-64) la valida AuthService con la regex
  public string ConfirmarPassword {get; set;} = string.Empty;
}
