namespace Warmth_API.DTOs.Carrito;

public class DetalleCarritoDto
{
    public int Id {get; set;} //Id del DetalleCarrito (el {id} de /carrito/items/{id})
    public int ProductoId {get; set;}
    public string Nombre {get; set;} = " ";
    public string ImagenUrl {get; set;} = "";
    public decimal Precio {get; set;} 
    public int Stock {get; set;}
    public bool Activo {get; set;}
    public int Cantidad {get; set;}
    public decimal Subtotal {get; set;}
}