using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace Warmth_API.Models;

public class Producto
{
  public int Id {get; set;}
  [MaxLength(150)] public string Nombre {get; set;} = string.Empty;
  public string Descripcion {get; set;} = string.Empty;
  [Precision(10, 2)] public decimal Precio {get; set;}
  public int Stock {get; set;}
  [MaxLength(500)] public string ImagenUrl {get; set;} = string.Empty;
  public int CategoriaId {get; set;}
  public bool Activo {get; set;} = true;
  public bool Destacado {get; set;}
  public DateTime FechaCreacion {get; set;}
  [JsonIgnore] public Categoria? Categoria {get; set;}
}
