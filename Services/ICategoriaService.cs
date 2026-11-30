using Warmth_API.Models;

namespace Warmth_API.Services;

public interface ICategoriaService
{
  List<Categoria> ObtenerActivas();
  List<Categoria> ObtenerTodas();
  Categoria Agregar(Categoria nueva);
  bool Actualizar(int id, Categoria actualizada); // false → 404
  bool Desactivar(int id);                        // false → 404
}
