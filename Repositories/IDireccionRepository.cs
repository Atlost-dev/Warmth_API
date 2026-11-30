using Warmth_API.Models;

namespace Warmth_API.Repositories;

public interface IDireccionRepository
{
  List<Direccion> ObtenerPorUsuario(int usuarioId);
  Direccion Agregar(Direccion direccion);
  bool Actualizar(int usuarioId, int id, Direccion datos);
  bool Eliminar(int usuarioId, int id);
}