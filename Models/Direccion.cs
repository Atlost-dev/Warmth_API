using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Warmth_API.Models;

public class Direccion
{
  public int Id {get; set;}
  [JsonIgnore] public int UsuarioId {get; set;} // Lo toma la API del token, nunca del cuerpo
  [MaxLength(150)] public string Calle {get; set;} = string.Empty;
  [MaxLength(20)] public string NumeroExterior {get; set;} = string.Empty;
  [MaxLength(20)] public string? NumeroInterior {get; set;}
  [MaxLength(100)] public string Colonia {get; set;} = string.Empty;
  [MaxLength(100)] public string Ciudad {get; set;} = string.Empty;
  [MaxLength(100)] public string Estado {get; set;} = string.Empty;
  [MaxLength(5)] public string CodigoPostal {get; set;} = string.Empty;
  [MaxLength(250)] public string? Referencias {get; set;}
  public bool Predeterminada {get; set;}
  [JsonIgnore] public Usuario? Usuario {get; set;}
}
