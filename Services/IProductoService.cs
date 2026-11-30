using Warmth_API.Models;

namespace Warmth_API.Services;

public interface IProductoService
{
  List<Producto> ObtenerCatalogo(int? categoriaId, string? buscar);
  List<Producto> ObtenerTodos();
  Producto? ObtenerPorId(int id, bool soloActivos); // null → 404
  Producto Agregar(Producto nuevo);
  bool Actualizar(int id, Producto actualizado);    // false → 404
  bool Desactivar(int id);                          // false → 404
  int? AjustarStock(int id, int ajuste);            // null → 404
}
