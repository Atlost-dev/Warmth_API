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

    public PedidoDto Crear(int usuarioId, CrearPedidoDto datos)
    {
        var metodoPago = Array.Find(ReglasNegocio.MetodosPago, metodo =>
            string.Equals(metodo, datos.MetodoPago.Trim(), StringComparison.OrdinalIgnoreCase));
        if (metodoPago is null)
            throw new ArgumentException("El método de pago no es válido.");

        return ConvertirAPedidoDto(_repository.CrearDesdeCarrito(usuarioId, datos.DireccionId, metodoPago));
    }

    public PedidoDto? Cancelar(int id, int usuarioId)
    {
        var pedido = _repository.ObtenerPorIdYUsuario(id, usuarioId);
        if (pedido is null)
            return null;

        if (pedido.Estado != ReglasNegocio.EstadoPendiente)
            throw new ArgumentException("Solo se pueden cancelar pedidos pendientes.");

        return GuardarEstado(pedido, ReglasNegocio.EstadoCancelado);
    }

    public List<PedidoDto> ObtenerTodos(string? estado)
    {
        var filtro = estado?.Trim();
        filtro = string.IsNullOrEmpty(filtro) ? null : NormalizarEstado(filtro) ?? filtro;

        return _repository.ObtenerTodos(filtro)
            .Select(ConvertirAPedidoDto)
            .ToList();
    }

    public PedidoDto? ActualizarEstado(int id, string estado)
    {
        var pedido = _repository.ObtenerPorId(id);
        if (pedido is null)
            return null;

        var nuevoEstado = NormalizarEstado(estado.Trim());
        if (nuevoEstado is null || !EsTransicionValida(pedido.Estado, nuevoEstado))
            throw new ArgumentException("La transición de estado del pedido no está permitida.");

        return GuardarEstado(pedido, nuevoEstado);
    }

    private PedidoDto GuardarEstado(Pedido pedido, string nuevoEstado)
    {
        if (!_repository.ActualizarEstado(pedido, nuevoEstado))
            throw new ArgumentException("El estado del pedido cambió. Consulta el pedido e inténtalo de nuevo.");

        pedido.Estado = nuevoEstado;
        return ConvertirAPedidoDto(pedido);
    }

    private static string? NormalizarEstado(string estado)
    {
        return Array.Find(ReglasNegocio.EstadosPedido,
            valido => string.Equals(valido, estado, StringComparison.OrdinalIgnoreCase));
    }

    private static bool EsTransicionValida(string actual, string siguiente)
    {
        return (actual, siguiente) switch
        {
            (ReglasNegocio.EstadoPendiente, ReglasNegocio.EstadoPagado or ReglasNegocio.EstadoCancelado) => true,
            (ReglasNegocio.EstadoPagado, ReglasNegocio.EstadoEnviado or ReglasNegocio.EstadoCancelado) => true,
            (ReglasNegocio.EstadoEnviado, ReglasNegocio.EstadoEntregado) => true,
            _ => false
        };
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
