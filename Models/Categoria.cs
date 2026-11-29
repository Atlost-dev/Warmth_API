using System.ComponentModel.DataAnnotations;

namespace Warmth_API.Models;

public class Categoria
{
  public int Id {get; set;}
  [MaxLength(100)] public string Nombre {get; set;} = string.Empty;
  [MaxLength(300)] public string? Descripcion {get; set;}
  public bool Activo {get; set;} = true;
}
