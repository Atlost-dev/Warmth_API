using Microsoft.EntityFrameworkCore;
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

  // Descuenta stock, guarda el pedido y vacía el carrito en una sola transacción
  public bool Crear(Pedido pedido, int carritoId)
  {
    using var transaccion = _context.Database.BeginTransaction();

    // La condición Stock >= Cantidad evita vender de más si dos clientes compran a la vez
    foreach (var detalle in pedido.Detalles.OrderBy(detalle => detalle.ProductoId))
    {
      var filasAfectadas = _context.Productos
        .Where(producto => producto.Id == detalle.ProductoId && producto.Activo && producto.Stock >= detalle.Cantidad)
        .ExecuteUpdate(cambios => cambios
          .SetProperty(producto => producto.Stock, producto => producto.Stock - detalle.Cantidad));

      if (filasAfectadas == 0)
        return false; // Sin Commit: la transacción se revierte al salir
    }

    // El folio usa el Id, que solo existe después de insertar; se pone uno temporal único
    pedido.Folio = Guid.NewGuid().ToString("N")[..20];
    _context.Pedidos.Add(pedido);
    _context.SaveChanges();
    pedido.Folio = $"W-{pedido.Id:D6}";
    _context.SaveChanges();

    _context.DetallesCarrito
      .Where(detalle => detalle.CarritoId == carritoId)
      .ExecuteDelete();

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
