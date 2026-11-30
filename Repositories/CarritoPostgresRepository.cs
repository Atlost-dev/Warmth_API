using Microsoft.EntityFrameworkCore;
using Warmth_API.Data;
using Warmth_API.Models;

namespace Warmth_API.Repositories;

public class CarritoPostgresRepository : ICarritoRepository
{
  private readonly PostgresDbContext _context;

  public CarritoPostgresRepository(PostgresDbContext context)
  {
    _context = context;
  }

  public Carrito ObtenerOCrearPorUsuario(int usuarioId)
  {
    var carrito = _context.Carritos
      .Include(c => c.Detalles)
        .ThenInclude(d => d.Producto)
          .ThenInclude(p => p!.Categoria) // Para no vender productos de una categoría desactivada
      .FirstOrDefault(c => c.UsuarioId == usuarioId);

    if (carrito != null)
      return carrito;

    carrito = new Carrito
    {
      UsuarioId = usuarioId,
      FechaActualizacion = DateTime.UtcNow
    };
    _context.Carritos.Add(carrito);
    _context.SaveChanges();
    return carrito;
  }

  public Producto? ObtenerProductoPorId(int productoId)
  {
    return _context.Productos
      .Include(p => p.Categoria)
      .FirstOrDefault(p => p.Id == productoId);
  }

  public void EliminarDetalle(DetalleCarrito detalle)
  {
    _context.DetallesCarrito.Remove(detalle);
  }

  public void GuardarCambios()
  {
    _context.SaveChanges();
  }
}