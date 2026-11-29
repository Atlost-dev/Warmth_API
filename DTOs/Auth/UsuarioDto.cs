namespace Warmth_API.DTOs.Auth;

// Sin PasswordHash, Activo ni FechaRegistro
public class UsuarioDto
{
  public int Id {get; set;}
  public string Nombre {get; set;} = string.Empty;
  public string Apellidos {get; set;} = string.Empty;
  public string Email {get; set;} = string.Empty;
  public string Telefono {get; set;} = string.Empty;
  public string Rol {get; set;} = string.Empty;
}
