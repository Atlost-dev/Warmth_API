namespace Warmth_API.DTOs.Admin;

public class ResumenDto
{
    public int TotalPedidos { get; set; }
    public decimal VentasTotales { get; set; }
    public ProductoStockBajoDto[] ProductosStockBajo { get; set; } = [];
}