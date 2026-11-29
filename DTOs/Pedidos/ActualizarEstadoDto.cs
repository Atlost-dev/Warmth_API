using System.ComponentModel.DataAnnotations;

namespace Warmth_API.DTOs.Pedidos;

public class ActualizarEstadoDto
{
    [Required, MaxLength(20)]
    public string Estado { get; set; } = string.Empty;
}