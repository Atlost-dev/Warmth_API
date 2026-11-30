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

    // Campo por campo: Id y FechaCreacion del cuerpo se ignoran
    existente.Nombre = producto.Nombre;
    existente.Descripcion = producto.Descripcion;
    existente.Precio = producto.Precio;
    existente.Stock = producto.Stock;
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
