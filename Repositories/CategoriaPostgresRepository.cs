using Warmth_API.Data;
using Warmth_API.Models;

namespace Warmth_API.Repositories;

public class CategoriaPostgresRepository : ICategoriaRepository
{
  private readonly PostgresDbContext _context;

  public CategoriaPostgresRepository(PostgresDbContext context)
  {
    _context = context;
  }

  public List<Categoria> ObtenerActivas()
  {
    return _context.Categorias.Where(c => c.Activo).OrderBy(c => c.Id).ToList();
  }

  public List<Categoria> ObtenerTodas()
  {
    return _context.Categorias.OrderBy(c => c.Id).ToList();
  }

  public Categoria? ObtenerPorId(int id)
  {
    return _context.Categorias.Find(id);
  }

  public bool ExisteNombre(string nombre, int excluirId)
  {
    var buscado = nombre.ToLower();
    return _context.Categorias.Any(c => c.Id != excluirId && c.Nombre.ToLower() == buscado);
  }

  public bool TieneProductosActivos(int id)
  {
    return _context.Productos.Any(p => p.CategoriaId == id && p.Activo);
  }

  public Categoria Agregar(Categoria categoria)
  {
    categoria.Id = 0;
    _context.Categorias.Add(categoria);
    _context.SaveChanges();
    return categoria;
  }

  public bool Actualizar(int id, Categoria categoria)
  {
    var existente = _context.Categorias.Find(id);
    if (existente == null)
      return false;

    // Campo por campo: el Id del cuerpo se ignora
    existente.Nombre = categoria.Nombre;
    existente.Descripcion = categoria.Descripcion;
    existente.Activo = categoria.Activo;
    _context.SaveChanges();
    return true;
  }

  public bool Desactivar(int id)
  {
    var existente = _context.Categorias.Find(id);
    if (existente == null)
      return false;

    existente.Activo = false; // Sin borrado físico (guía §2)
    _context.SaveChanges();
    return true;
  }
}
