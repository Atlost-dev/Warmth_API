using Warmth_API.DTOs.Carrito;

namespace Warmth_API.Services;

public interface ICarritoService
{
  CarritoDto Obtener(int usuarioId);
  CarritoDto? AgregarItem(int usuarioId, AgregarItemDto dto);
  CarritoDto? ActualizarCantidad(int usuarioId, int detalleId, int cantidad);
  CarritoDto? EliminarItem(int usuarioId, int detalleId);
}