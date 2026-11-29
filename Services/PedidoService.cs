using Warmth_API.DTOs.Admin;
using Warmth_API.DTOs.Pedidos;
using Warmth_API.Models;
using Warmth_API.Repositories;

namespace Warmth_API.Services;

public class PedidoService : IPedidoService
{
    private readonly IPedidoRepository _repository;

    public PedidoService(IPedidoRepository repository)
    {
        _repository = repository;
    }

    public List<PedidoDto> ObtenerPorUsuario(int usuarioId)
    {
        return _repository.ObtenerPorUsuario(usuarioId)
            .Select(ConvertirAPedidoDto)
            .ToList();
    }

    public PedidoDto? ObtenerPorIdYUsuario(int id, int usuarioId)
    {
        var pedido = _repository.ObtenerPorIdYUsuario(id, usuarioId);

        return pedido is null ? null : ConvertirAPedidoDto(pedido);
    }

    public ResumenDto ObtenerResumen()
    {
        return new ResumenDto
        {
            TotalPedidos = _repository.ContarPedidos(),
            VentasTotales = _repository.SumarVentas(ReglasNegocio.EstadoCancelado),
            ProductosStockBajo = _repository.ObtenerProductosStockBajo(ReglasNegocio.StockBajo)
        };
    }

    private static PedidoDto ConvertirAPedidoDto(Pedido pedido)
    {
        var cliente = pedido.Usuario;

        return new PedidoDto
        {
            Id = pedido.Id,
            Folio = pedido.Folio,
            UsuarioId = pedido.UsuarioId,
            DireccionId = pedido.DireccionId,
            FechaCreacion = pedido.FechaCreacion,
            Estado = pedido.Estado,
            MetodoPago = pedido.MetodoPago,
            DireccionEnvio = pedido.DireccionEnvio,
            Subtotal = pedido.Subtotal,
            CostoEnvio = pedido.CostoEnvio,
            Total = pedido.Total,
            Cliente = cliente is null
                ? string.Empty
                : $"{cliente.Nombre} {cliente.Apellidos}".Trim(),
            Items = pedido.Detalles.Select(detalle => new DetallePedidoDto
            {
                ProductoId = detalle.ProductoId,
                Nombre = detalle.Producto?.Nombre ?? string.Empty,
                ImagenUrl = detalle.Producto?.ImagenUrl ?? string.Empty,
                Cantidad = detalle.Cantidad,
                PrecioUnitario = detalle.PrecioUnitario,
                Subtotal = detalle.Subtotal
            }).ToArray()
        };
    }
}