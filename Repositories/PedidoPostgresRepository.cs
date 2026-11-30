using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Warmth_API.Data;
using Warmth_API.DTOs.Admin;
using Warmth_API.Models;
using Warmth_API.Services;

namespace Warmth_API.Repositories;

public class PedidoPostgresRepository : IPedidoRepository
{
  private readonly PostgresDbContext _context;

  public PedidoPostgresRepository(PostgresDbContext context)
  {
    _context = context;
  }

  public List<Pedido> ObtenerPorUsuario(int usuarioId)
  {
    return ConsultarPedidos()
      .Where(pedido => pedido.UsuarioId == usuarioId)
      .OrderByDescending(pedido => pedido.FechaCreacion)
      .ThenByDescending(pedido => pedido.Id)
      .ToList();
  }

  public Pedido? ObtenerPorIdYUsuario(int id, int usuarioId)
  {
    return ConsultarPedidos()
      .FirstOrDefault(pedido => pedido.Id == id && pedido.UsuarioId == usuarioId);
  }

  public Pedido CrearDesdeCarrito(int usuarioId, int direccionId, string metodoPago)
  {
    try
    {
      using var transaccion = _context.Database.BeginTransaction(IsolationLevel.Serializable);
      var carrito = _context.Carritos
        .Include(actual => actual.Usuario)
        .Include(actual => actual.Detalles)
          .ThenInclude(detalle => detalle.Producto)
        .SingleOrDefault(actual => actual.UsuarioId == usuarioId);
      if (carrito is null || carrito.Detalles.Count == 0)
        throw new ArgumentException("El carrito está vacío.");

      var direccion = _context.Direcciones.AsNoTracking()
        .SingleOrDefault(actual => actual.Id == direccionId && actual.UsuarioId == usuarioId);
      if (direccion is null)
        throw new ArgumentException("Selecciona una dirección de envío válida.");

      var ahora = DateTime.UtcNow;
      var pedido = new Pedido
      {
        UsuarioId = usuarioId,
        Usuario = carrito.Usuario,
        DireccionId = direccionId,
        DireccionEnvio = FormatearDireccion(direccion),
        FechaCreacion = ahora,
        Estado = ReglasNegocio.EstadoPendiente,
        MetodoPago = metodoPago,
        // El índice de folio es único también durante el primer INSERT.
        Folio = $"T-{Guid.NewGuid().ToString("N")[..18]}"
      };

      foreach (var detalle in carrito.Detalles.OrderBy(detalle => detalle.ProductoId))
      {
        var producto = detalle.Producto!;
        var filasAfectadas = _context.Productos
          .Where(actual => actual.Id == producto.Id && actual.Activo && actual.Stock >= detalle.Cantidad
            && actual.Categoria != null && actual.Categoria.Activo)
          .ExecuteUpdate(cambios => cambios
            .SetProperty(actual => actual.Stock, actual => actual.Stock - detalle.Cantidad));

        if (filasAfectadas == 0)
          throw new InvalidOperationException($"No hay existencias suficientes o {producto.Nombre} ya no está disponible.");

        pedido.Detalles.Add(new DetallePedido
        {
          ProductoId = producto.Id,
          Producto = producto,
          Cantidad = detalle.Cantidad,
          PrecioUnitario = producto.Precio,
          Subtotal = producto.Precio * detalle.Cantidad
        });
      }

      pedido.Subtotal = pedido.Detalles.Sum(detalle => detalle.Subtotal);
      pedido.CostoEnvio = pedido.Subtotal >= ReglasNegocio.UmbralEnvioGratis
        ? 0m
        : ReglasNegocio.CostoEnvio;
      pedido.Total = pedido.Subtotal + pedido.CostoEnvio;

      _context.Pedidos.Add(pedido);
      _context.SaveChanges();

      pedido.Folio = $"W-{pedido.Id:D6}";
      _context.DetallesCarrito.RemoveRange(carrito.Detalles);
      carrito.FechaActualizacion = ahora;
      _context.SaveChanges();
      transaccion.Commit();
      return pedido;
    }
    catch (DbUpdateConcurrencyException ex)
    {
      throw new InvalidOperationException("El carrito cambió mientras se confirmaba el pedido. Vuelve a revisarlo.", ex);
    }
    catch (Exception ex) when (ex.GetBaseException() is PostgresException
      { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected })
    {
      throw new InvalidOperationException("El carrito o el inventario cambiaron. Vuelve a revisarlos.", ex);
    }
  }

  private static string FormatearDireccion(Direccion direccion)
  {
    var calle = $"{direccion.Calle} {direccion.NumeroExterior}";
    if (!string.IsNullOrWhiteSpace(direccion.NumeroInterior))
      calle += $" Int. {direccion.NumeroInterior}";

    var resumen = $"{calle}, {direccion.Colonia}, {direccion.Ciudad}, {direccion.Estado}, C.P. {direccion.CodigoPostal}";
    return string.IsNullOrWhiteSpace(direccion.Referencias)
      ? resumen
      : $"{resumen}. Referencias: {direccion.Referencias}";
  }

  public List<Pedido> ObtenerTodos(string? estado)
  {
    var consulta = ConsultarPedidos();
    if (estado is not null)
      consulta = consulta.Where(pedido => pedido.Estado == estado);

    return consulta
      .OrderByDescending(pedido => pedido.FechaCreacion)
      .ThenByDescending(pedido => pedido.Id)
      .ToList();
  }

  public Pedido? ObtenerPorId(int id)
  {
    return ConsultarPedidos().FirstOrDefault(pedido => pedido.Id == id);
  }

  public bool ActualizarEstado(Pedido pedido, string estado)
  {
    using var transaccion = _context.Database.BeginTransaction();

    // La condición evita aplicar dos cambios sobre el mismo estado anterior.
    var filasAfectadas = _context.Pedidos
      .Where(actual => actual.Id == pedido.Id && actual.Estado == pedido.Estado)
      .ExecuteUpdate(cambios => cambios.SetProperty(actual => actual.Estado, estado));

    if (filasAfectadas == 0)
      return false;

    if (estado == ReglasNegocio.EstadoCancelado)
    {
      foreach (var detalle in pedido.Detalles.OrderBy(detalle => detalle.ProductoId))
      {
        _context.Productos
          .Where(producto => producto.Id == detalle.ProductoId)
          .ExecuteUpdate(cambios => cambios
            .SetProperty(producto => producto.Stock, producto => producto.Stock + detalle.Cantidad));
      }
    }

    transaccion.Commit();
    return true;
  }

  public int ContarPedidos()
  {
    return _context.Pedidos.Count();
  }

  public decimal SumarVentas(string estadoExcluido)
  {
    return _context.Pedidos
      .Where(pedido => pedido.Estado != estadoExcluido)
      .Sum(pedido => (decimal?)pedido.Total) ?? 0m;
  }

  public ProductoStockBajoDto[] ObtenerProductosStockBajo(int limite)
  {
    return _context.Productos
      .Where(producto => producto.Activo && producto.Stock <= limite)
      .OrderBy(producto => producto.Stock)
      .ThenBy(producto => producto.Id)
      .Select(producto => new ProductoStockBajoDto
      {
        Id = producto.Id,
        Nombre = producto.Nombre,
        Categoria = producto.Categoria != null
          ? producto.Categoria.Nombre
          : string.Empty,
        Stock = producto.Stock
      })
      .ToArray();
  }

  private IQueryable<Pedido> ConsultarPedidos()
  {
    return _context.Pedidos
      .AsNoTracking()
      .Include(pedido => pedido.Usuario)
      .Include(pedido => pedido.Detalles)
        .ThenInclude(detalle => detalle.Producto);
  }
}
