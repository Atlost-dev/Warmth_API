using Warmth_API.DTOs.Admin;
using Warmth_API.DTOs.Pedidos;
using Warmth_API.Models;
using Warmth_API.Repositories;

namespace Warmth_API.Services;

public class PedidoService : IPedidoService
{
    private readonly IPedidoRepository _repository;
    private readonly ICarritoRepository _carritoRepository;
    private readonly IDireccionRepository _direccionRepository;

    public PedidoService(
        IPedidoRepository repository,
        ICarritoRepository carritoRepository,
        IDireccionRepository direccionRepository)
    {
        _repository = repository;
        _carritoRepository = carritoRepository;
        _direccionRepository = direccionRepository;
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
        var metodoPago = Array.Find(ReglasNegocio.MetodosPago,
            valido => string.Equals(valido, datos.MetodoPago?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException("El método de pago no es válido.");

        // Solo direcciones del usuario del token: así nadie usa la dirección de otro
        var direccion = _direccionRepository.ObtenerPorUsuario(usuarioId)
            .FirstOrDefault(d => d.Id == datos.DireccionId)
            ?? throw new ArgumentException("La dirección de envío no existe.");

        var carrito = _carritoRepository.ObtenerOCrearPorUsuario(usuarioId);
        if (carrito.Detalles.Count == 0)
            throw new ArgumentException("Tu carrito está vacío.");

        var detalles = new List<DetallePedido>();
        foreach (var item in carrito.Detalles.OrderBy(d => d.Id))
        {
            var producto = item.Producto;
            if (producto is null || !producto.Activo || producto.Categoria is { Activo: false })
                throw new ArgumentException($"El producto {producto?.Nombre} ya no está disponible.");

            if (item.Cantidad > producto.Stock)
                throw new ArgumentException($"Solo hay {producto.Stock} unidades de {producto.Nombre} en stock.");

            // El precio se copia ahora: si el admin lo cambia después, el pedido no cambia
            detalles.Add(new DetallePedido
            {
                ProductoId = producto.Id,
                Cantidad = item.Cantidad,
                PrecioUnitario = producto.Precio,
                Subtotal = producto.Precio * item.Cantidad
            });
        }

        var subtotal = detalles.Sum(d => d.Subtotal);
        var costoEnvio = subtotal >= ReglasNegocio.UmbralEnvioGratis ? 0m : ReglasNegocio.CostoEnvio;

        var pedido = new Pedido
        {
            UsuarioId = usuarioId,
            DireccionId = direccion.Id,
            FechaCreacion = DateTime.UtcNow,
            Estado = ReglasNegocio.EstadoPendiente,
            MetodoPago = metodoPago,
            DireccionEnvio = FormatearDireccion(direccion),
            Subtotal = subtotal,
            CostoEnvio = costoEnvio,
            Total = subtotal + costoEnvio,
            Detalles = detalles
        };

        if (!_repository.Crear(pedido, carrito.Id))
            throw new ArgumentException("Uno de los productos se agotó mientras confirmabas. Revisa tu carrito.");

        // Se vuelve a leer para devolver nombres e imágenes igual que en el historial
        return ConvertirAPedidoDto(_repository.ObtenerPorIdYUsuario(pedido.Id, usuarioId)!);
    }

    public PedidoDto? Cancelar(int id, int usuarioId)
    {
        var pedido = _repository.ObtenerPorIdYUsuario(id, usuarioId);
        if (pedido is null)
            return null;

        if (pedido.Estado != ReglasNegocio.EstadoPendiente)
            throw new ArgumentException("Solo puedes cancelar pedidos pendientes.");

        // ActualizarEstado regresa el stock al cancelar
        if (!_repository.ActualizarEstado(pedido, ReglasNegocio.EstadoCancelado, devolverStock: true))
            throw new InvalidOperationException("El estado del pedido cambió. Consulta el pedido e inténtalo de nuevo.");

        pedido.Estado = ReglasNegocio.EstadoCancelado;
        return ConvertirAPedidoDto(pedido);
    }

    private static string FormatearDireccion(Direccion d)
    {
        var numero = string.IsNullOrWhiteSpace(d.NumeroInterior)
            ? $"#{d.NumeroExterior}"
            : $"#{d.NumeroExterior} Int. {d.NumeroInterior}";

        return $"{d.Calle} {numero}, Col. {d.Colonia}, C.P. {d.CodigoPostal}, {d.Ciudad}, {d.Estado}";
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

        var devolverStock = nuevoEstado == ReglasNegocio.EstadoCancelado;
        if (!_repository.ActualizarEstado(pedido, nuevoEstado, devolverStock))
            throw new InvalidOperationException("El estado del pedido cambió. Consulta el pedido e inténtalo de nuevo.");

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
