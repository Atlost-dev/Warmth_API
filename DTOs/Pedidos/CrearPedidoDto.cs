using System.ComponentModel.DataAnnotations;

namespace Warmth_API.DTOs.Pedidos;

public class CrearPedidoDto
{
    [Range(1, int.MaxValue)]
    public int DireccionId { get; set; }

    [Required, MaxLength(30)]
    public string MetodoPago { get; set; } = string.Empty;
}