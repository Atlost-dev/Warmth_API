using System.Text.Json.Serialization;

namespace Warmth_API.Models;

public class Carrito
{
  public int Id {get; set;}
  public int UsuarioId {get; set;}
  public DateTime FechaActualizacion {get; set;}
  public List<DetalleCarrito> Detalles {get; set;} = [];
  [JsonIgnore] public Usuario? Usuario {get; set;}
}
