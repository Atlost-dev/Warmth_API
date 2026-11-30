using Warmth_API.DTOs.Auth;

namespace Warmth_API.Services;

public interface IAuthService
{
  AuthRespuestaDto Registrar(RegistroDto dto);
  AuthRespuestaDto? IniciarSesion(LoginDto dto);                     // null → 401
  UsuarioDto? ObtenerPerfil(int usuarioId);                          // null → 404
  UsuarioDto? ActualizarPerfil(int usuarioId, ActualizarPerfilDto dto); // null → 404
}
