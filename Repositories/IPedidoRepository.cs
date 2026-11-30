using Warmth_API.Models;
using Warmth_API.DTOs.Admin;

namespace Warmth_API.Repositories;

public interface IPedidoRepository
{
    List<Pedido> ObtenerPorUsuario(int usuarioId);

    Pedido? ObtenerPorIdYUsuario(int id, int usuarioId);

    List<Pedido> ObtenerTodos(string? estado);

    Pedido? ObtenerPorId(int id);

    bool ActualizarEstado(Pedido pedido, string estado, bool devolverStock);

    bool Crear(Pedido pedido, int carritoId);

    int ContarPedidos();

    decimal SumarVentas(string estadoExcluido);

    ProductoStockBajoDto[] ObtenerProductosStockBajo(int limite);
}
