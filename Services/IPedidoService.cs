using Warmth_API.DTOs.Admin;
using Warmth_API.DTOs.Pedidos;


namespace Warmth_API.Services;

public interface IPedidoService
{
    List<PedidoDto> ObtenerPorUsuario(int usuarioId);

    PedidoDto? ObtenerPorIdYUsuario(int id, int usuarioId);

    PedidoDto Crear(int usuarioId, CrearPedidoDto datos);

    PedidoDto? Cancelar(int id, int usuarioId);

    List<PedidoDto> ObtenerTodos(string? estado);

    PedidoDto? ActualizarEstado(int id, string estado);

    ResumenDto ObtenerResumen();
}

