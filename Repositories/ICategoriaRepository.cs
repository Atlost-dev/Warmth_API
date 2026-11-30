using Warmth_API.Models;

namespace Warmth_API.Repositories;

public interface ICategoriaRepository
{
  List<Categoria> ObtenerActivas();                   // Catálogo público
  List<Categoria> ObtenerTodas();                     // Admin (incluye inactivas)
  Categoria? ObtenerPorId(int id);
  bool ExisteNombre(string nombre, int excluirId);    // Sin distinguir mayúsculas; excluirId = la que se está editando
  bool TieneProductosActivos(int id);
  Categoria Agregar(Categoria categoria);
  bool Actualizar(int id, Categoria categoria);
  bool Desactivar(int id);
}
