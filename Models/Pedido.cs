using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace Warmth_API.Models;

public class Pedido
{
  public int Id {get; set;}
  [MaxLength(20)] public string Folio {get; set;} = string.Empty;
  public int UsuarioId {get; set;}
  public int? DireccionId {get; set;} // Queda en null si el cliente borra la dirección
  public DateTime FechaCreacion {get; set;}
  [MaxLength(20)] public string Estado {get; set;} = string.Empty;
  [MaxLength(30)] public string MetodoPago {get; set;} = string.Empty;
  public string DireccionEnvio {get; set;} = string.Empty; // Copia de la dirección al confirmar
  [Precision(10, 2)] public decimal Subtotal {get; set;}
  [Precision(10, 2)] public decimal CostoEnvio {get; set;}
  [Precision(10, 2)] public decimal Total {get; set;}
  public List<DetallePedido> Detalles {get; set;} = [];
  [JsonIgnore] public Usuario? Usuario {get; set;}
  [JsonIgnore] public Direccion? Direccion {get; set;}
}
