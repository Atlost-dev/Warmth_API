using Warmth_API.DTOs.Admin;
using Warmth_API.DTOs.Pedidos;


namespace Warmth_API.Services;

public interface IPedidoService
{
    List<PedidoDto> ObtenerPorUsuario(int usuarioId);

    PedidoDto? ObtenerPorIdYUsuario(int id, int usuarioId);

    ResumenDto ObtenerResumen();
}

