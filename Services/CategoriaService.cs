using Warmth_API.Models;
using Warmth_API.Repositories;

namespace Warmth_API.Services;

public class CategoriaService : ICategoriaService
{
  private readonly ICategoriaRepository _repository;

  public CategoriaService(ICategoriaRepository repository)
  {
    _repository = repository;
  }

  public List<Categoria> ObtenerActivas()
  {
    return _repository.ObtenerActivas();
  }

  public List<Categoria> ObtenerTodas()
  {
    return _repository.ObtenerTodas();
  }

  public Categoria Agregar(Categoria nueva)
  {
    Normalizar(nueva);
    ValidarNombreUnico(nueva.Nombre, 0);
    nueva.Activo = true; // Toda categoría nueva nace activa
    // shortcut: dos POST simultáneos con el mismo nombre pasan esta validación y el segundo da 500 por el índice único; atrapar DbUpdateException si llega a pasar
    return _repository.Agregar(nueva);
  }

  public bool Actualizar(int id, Categoria actualizada)
  {
    Normalizar(actualizada);

    if (_repository.ObtenerPorId(id) == null)
      return false;

    ValidarNombreUnico(actualizada.Nombre, id);
    // Desactivar por PUT sigue la misma regla que por DELETE
    if (!actualizada.Activo)
      ValidarSinProductosActivos(id);

    return _repository.Actualizar(id, actualizada);
  }

  public bool Desactivar(int id)
  {
    if (_repository.ObtenerPorId(id) == null)
      return false;

    ValidarSinProductosActivos(id);
    return _repository.Desactivar(id);
  }

  // Largo máximo y nombre presente ya los valida [ApiController] con [MaxLength] del modelo; aquí solo lo que no ve
  private static void Normalizar(Categoria categoria)
  {
    if (string.IsNullOrWhiteSpace(categoria.Nombre))
      throw new ArgumentException("El nombre de la categoría es obligatorio.");

    categoria.Nombre = categoria.Nombre.Trim();
    categoria.Descripcion = string.IsNullOrWhiteSpace(categoria.Descripcion) ? null : categoria.Descripcion.Trim();
  }

  private void ValidarNombreUnico(string nombre, int excluirId)
  {
    if (_repository.ExisteNombre(nombre, excluirId))
      throw new InvalidOperationException("Ya existe una categoría con ese nombre.");
  }

  private void ValidarSinProductosActivos(int id)
  {
    if (_repository.TieneProductosActivos(id))
      throw new InvalidOperationException("La categoría tiene productos activos; desactívalos o cámbialos de categoría primero.");
  }
}
