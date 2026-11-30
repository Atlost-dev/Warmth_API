using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Warmth_API.DTOs.Auth;
using Warmth_API.Services;

namespace Warmth_API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
  private readonly IAuthService _service;

  public AuthController(IAuthService service)
  {
    _service = service;
  }

  // POST - Registrar un cliente (queda con sesión iniciada)
  [AllowAnonymous]
  [EnableRateLimiting("login")] // También limitado
  [HttpPost("registro")]
  public IActionResult Registrar(RegistroDto dto)
  {
    try
    {
      var respuesta = _service.Registrar(dto);
      return CreatedAtAction(nameof(ObtenerPerfil), respuesta);
    }
    catch (ArgumentException ex)
    {
      return BadRequest(new { mensaje = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
      return Conflict(new { mensaje = ex.Message });
    }
  }

  // POST - Iniciar sesión
  [AllowAnonymous]
  [EnableRateLimiting("login")]
  [HttpPost("login")]
  public IActionResult IniciarSesion(LoginDto dto)
  {
    var respuesta = _service.IniciarSesion(dto);

    if (respuesta == null)
      return Unauthorized(new { mensaje = "Correo o contraseña incorrectos" });

    return Ok(respuesta);
  }

  // GET - Datos del usuario del token
  [Authorize]
  [HttpGet("perfil")]
  public IActionResult ObtenerPerfil()
  {
    var perfil = _service.ObtenerPerfil(UsuarioId());

    if (perfil == null)
      return NotFound(new { mensaje = "No se encontró el usuario" });

    return Ok(perfil);
  }

  // PUT - Actualizar nombre, apellidos y teléfono
  [Authorize]
  [HttpPut("perfil")]
  public IActionResult ActualizarPerfil(ActualizarPerfilDto dto)
  {
    try
    {
      var perfil = _service.ActualizarPerfil(UsuarioId(), dto);

      if (perfil == null)
        return NotFound(new { mensaje = "No se encontró el usuario" });

      return Ok(perfil);
    }
    catch (ArgumentException ex)
    {
      return BadRequest(new { mensaje = ex.Message });
    }
  }

  // El Id siempre sale del token, nunca del cuerpo ni de la URL
  private int UsuarioId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
