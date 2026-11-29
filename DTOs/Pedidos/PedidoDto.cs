namespace Warmth_API.DTOs.Pedidos;

public class PedidoDto
{
    public int Id { get; set; }
    public string Folio { get; set; } = string.Empty;
    public int UsuarioId { get; set; }
    public int? DireccionId { get; set; }
    public DateTime FechaCreacion { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string MetodoPago { get; set; } = string.Empty;
    public string DireccionEnvio { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal CostoEnvio { get; set; }
    public decimal Total { get; set; }
    public string Cliente { get; set; } = string.Empty;
    public DetallePedidoDto[] Items { get; set; } = [];
}