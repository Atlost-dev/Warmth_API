using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Warmth_API.Models;

public class Usuario
{
  public int Id {get; set;}
  [MaxLength(100)] public string Nombre {get; set;} = string.Empty;
  [MaxLength(100)] public string Apellidos {get; set;} = string.Empty;
  [MaxLength(150)] public string Email {get; set;} = string.Empty;
  [MaxLength(10)] public string Telefono {get; set;} = string.Empty;
  [JsonIgnore] public string PasswordHash {get; set;} = string.Empty; // Nunca sale en una respuesta
  [MaxLength(20)] public string Rol {get; set;} = string.Empty;
  public DateTime FechaRegistro {get; set;}
  public bool Activo {get; set;} = true;
}
