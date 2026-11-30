using System.Text.RegularExpressions;
using Warmth_API.Models;
using Warmth_API.Repositories;

namespace Warmth_API.Services;

public class DireccionService : IDireccionService
{
  // [0-9] y \z: en .NET \d acepta dígitos de otros alfabetos y $ acepta "\n" final
  private const string RegexCodigoPostal = @"^[0-9]{5}\z";

  private readonly IDireccionRepository _repository;

  public DireccionService(IDireccionRepository repository)
  {
    _repository = repository;
  }

  public List<Direccion> ObtenerDelUsuario(int usuarioId)
  {
    return _repository.ObtenerPorUsuario(usuarioId);
  }

  public Direccion Agregar(int usuarioId, Direccion direccion)
  {
    var limpia = ValidarYNormalizar(usuarioId, direccion);
    return _repository.Agregar(limpia);
  }

  public bool Actualizar(int usuarioId, int id, Direccion direccion)
  {
    var limpia = ValidarYNormalizar(usuarioId, direccion);
    return _repository.Actualizar(usuarioId, id, limpia);
  }

  public bool Eliminar(int usuarioId, int id)
  {
    return _repository.Eliminar(usuarioId, id);
  }

  private static Direccion ValidarYNormalizar(int usuarioId, Direccion direccion)
  {
    if (string.IsNullOrWhiteSpace(direccion.Calle))
      throw new ArgumentException("La calle es obligatoria.");

    if (string.IsNullOrWhiteSpace(direccion.NumeroExterior))
      throw new ArgumentException("El número exterior es obligatorio.");

    if (string.IsNullOrWhiteSpace(direccion.Colonia))
      throw new ArgumentException("La colonia es obligatoria.");

    if (string.IsNullOrWhiteSpace(direccion.Ciudad))
      throw new ArgumentException("La ciudad es obligatoria.");

    if (string.IsNullOrWhiteSpace(direccion.Estado))
      throw new ArgumentException("El estado es obligatorio.");

    var cp = (direccion.CodigoPostal ?? string.Empty).Trim();
    if (!Regex.IsMatch(cp, RegexCodigoPostal))
      throw new ArgumentException("El código postal debe tener exactamente 5 dígitos.");

    return new Direccion
    {
      UsuarioId = usuarioId, // Siempre del token, nunca del cuerpo
      Calle = direccion.Calle.Trim(),
      NumeroExterior = direccion.NumeroExterior.Trim(),
      NumeroInterior = string.IsNullOrWhiteSpace(direccion.NumeroInterior)
        ? null
        : direccion.NumeroInterior.Trim(),
      Colonia = direccion.Colonia.Trim(),
      Ciudad = direccion.Ciudad.Trim(),
      Estado = direccion.Estado.Trim(),
      CodigoPostal = cp,
      Referencias = string.IsNullOrWhiteSpace(direccion.Referencias)
        ? null
        : direccion.Referencias.Trim(),
      Predeterminada = direccion.Predeterminada
    };
  }
}