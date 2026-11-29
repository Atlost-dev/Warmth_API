using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace Warmth_API.Models;

public class DetallePedido
{
  public int Id {get; set;}
  public int PedidoId {get; set;}
  public int ProductoId {get; set;}
  public int Cantidad {get; set;}
  [Precision(10, 2)] public decimal PrecioUnitario {get; set;} // Precio congelado al comprar
  [Precision(10, 2)] public decimal Subtotal {get; set;}
  [JsonIgnore] public Pedido? Pedido {get; set;}
  [JsonIgnore] public Producto? Producto {get; set;}
}
