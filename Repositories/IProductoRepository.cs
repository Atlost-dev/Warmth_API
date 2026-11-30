using Warmth_API.Models;

namespace Warmth_API.Repositories;

public interface IProductoRepository
{
  List<Producto> ObtenerActivos(int? categoriaId, string? buscar); // Catálogo público
  List<Producto> ObtenerTodos();                                   // Admin (incluye inactivos)
  Producto? ObtenerPorId(int id);                                  // Incluye su Categoria
  Producto Agregar(Producto producto);
  bool Actualizar(int id, Producto producto);
  bool Desactivar(int id);
  int? AjustarStock(int id, int ajuste);                           // Stock resultante; null → no existe
  List<Producto> ObtenerStockBajo(int limite);                     // Resumen del admin (Issue 4)
}
