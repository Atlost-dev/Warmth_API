using Warmth_API.Models;

namespace Warmth_API.Services;

public interface IDireccionService
{
    List<Direccion> ObtenerDelUsuario(int usuarioId);
    Direccion Agregar(int usuarioIsd, Direccion direccion);
    bool Actualizar(int usuarioId, int id, Direccion direccion);
    bool Eliminar(int usuarioId, int id);
}