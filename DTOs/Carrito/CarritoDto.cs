namespace Warmth_API.DTOs.Carrito;

public class CarritoDto
{
    public int Id {get; set;}
    public DateTime FechaActualizacion {get; set;}
    public List<DetalleCarritoDto> Items {get; set;} = [];
    public int CantidadArticulos {get; set;}
    public decimal Subtotal {get; set;}
    public decimal CostoEnvio {get; set;}
    public decimal Total {get; set;}
}