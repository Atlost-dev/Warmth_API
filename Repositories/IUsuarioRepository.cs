using Warmth_API.Models;

namespace Warmth_API.Repositories;

public interface IUsuarioRepository
{
  Usuario? ObtenerPorId(int id);
  Usuario? ObtenerPorEmail(string email); // El email ya debe venir normalizado (minúsculas, sin espacios)
  bool ExisteAdministrador();
  Usuario Agregar(Usuario usuario);       // También crea su carrito vacío
  void Actualizar(Usuario usuario);
}
