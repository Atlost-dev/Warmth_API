using Microsoft.EntityFrameworkCore;
using Warmth_API.Data;
using Warmth_API.Models;

namespace Warmth_API.Repositories;

public class ProductoPostgresRepository : IProductoRepository
{
  private readonly PostgresDbContext _context;

  public ProductoPostgresRepository(PostgresDbContext context)
  {
    _context = context;
  }

  public List<Producto> ObtenerActivos(int? categoriaId, string? buscar)
  {
    // La consulta se arma por partes y se ejecuta una sola vez en el ToList()
    var consulta = _context.Productos.Where(p => p.Activo && p.Categoria!.Activo);

    if (categoriaId != null)
      consulta = consulta.Where(p => p.CategoriaId == categoriaId);

    if (!string.IsNullOrWhiteSpace(buscar))
    {
      // Se escapan % y _ para que se busquen como texto y no como comodines
      var patron = "%" + buscar.Trim().Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_") + "%";
      consulta = consulta.Where(p => EF.Functions.ILike(p.Nombre, patron, @"\"));
    }

    return consulta.OrderBy(p => p.Id).ToList();
  }

  public List<Producto> ObtenerTodos()
  {
    return _context.Productos.OrderBy(p => p.Id).ToList();
  }

  public Producto? ObtenerPorId(int id)
  {
    return _context.Productos.Include(p => p.Categoria).FirstOrDefault(p => p.Id == id);
  }

  public Producto Agregar(Producto producto)
  {
    producto.Id = 0;
    _context.Productos.Add(producto);
    _context.SaveChanges();
    return producto;
  }

  public bool Actualizar(int id, Producto producto)
  {
    var existente = _context.Productos.Find(id);
    if (existente == null)
      return false;

    // Campo por campo: Id, FechaCreacion y Stock del cuerpo se ignoran.
    // El stock solo cambia con AjustarStock: un valor fijo del formulario borraría las ventas hechas mientras estaba abierto
    existente.Nombre = producto.Nombre;
    existente.Descripcion = producto.Descripcion;
    existente.Precio = producto.Precio;
    existente.ImagenUrl = producto.ImagenUrl;
    existente.CategoriaId = producto.CategoriaId;
    existente.Activo = producto.Activo;
    existente.Destacado = producto.Destacado;
    _context.SaveChanges();
    return true;
  }

  public bool Desactivar(int id)
  {
    var existente = _context.Productos.Find(id);
    if (existente == null)
      return false;

    existente.Activo = false; // Sin borrado físico (guía §2)
    _context.SaveChanges();
    return true;
  }

  public int? AjustarStock(int id, int ajuste)
  {
    // Se suma al valor actual en la base (igual que crear/cancelar pedidos), así no se pisa una venta.
    // La condición evita dejar stock negativo aunque haya una compra al mismo tiempo.
    // Se compara en long: en int, un ajuste enorme desbordaría en PostgreSQL y daría 500 en vez de 400
    var filasAfectadas = _context.Productos
      .Where(p => p.Id == id && (long)p.Stock + ajuste >= 0 && (long)p.Stock + ajuste <= int.MaxValue)
      .ExecuteUpdate(cambios => cambios.SetProperty(p => p.Stock, p => p.Stock + ajuste));

    if (filasAfectadas == 0)
    {
      if (!_context.Productos.Any(p => p.Id == id))
        return null;

      throw new ArgumentException("El ajuste dejaría el stock en negativo o por encima del máximo permitido.");
    }

    return _context.Productos.Where(p => p.Id == id).Select(p => p.Stock).First();
  }

  public List<Producto> ObtenerStockBajo(int limite)
  {
    // Solo activos: un producto dado de baja no hace falta resurtirlo
    return _context.Productos
      .Include(p => p.Categoria)
      .Where(p => p.Activo && p.Stock <= limite)
      .OrderBy(p => p.Stock)
      .ToList();
  }
}
