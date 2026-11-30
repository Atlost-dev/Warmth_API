using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Warmth_API.Models;
using Warmth_API.Services;

namespace Warmth_API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriasController : ControllerBase
{
  private readonly ICategoriaService _service;

  public CategoriasController(ICategoriaService service)
  {
    _service = service;
  }

  // GET - Categorías activas (catálogo público)
  [AllowAnonymous]
  [HttpGet]
  public IActionResult ObtenerActivas()
  {
    return Ok(_service.ObtenerActivas());
  }

  // POST - Crear categoría
  [Authorize(Roles = ReglasNegocio.RolAdministrador)]
  [HttpPost]
  public IActionResult Agregar(Categoria nueva)
  {
    try
    {
      var creada = _service.Agregar(nueva);
      return CreatedAtAction(nameof(ObtenerActivas), creada);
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

  // PUT - Actualizar (con "activo": true se reactiva)
  [Authorize(Roles = ReglasNegocio.RolAdministrador)]
  [HttpPut("{id:int}")]
  public IActionResult Actualizar(int id, Categoria actualizada)
  {
    try
    {
      if (!_service.Actualizar(id, actualizada))
        return NotFound(new { mensaje = $"No se encontró la categoría con Id {id}" });

      return NoContent();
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

  // DELETE - Desactivar (no borra)
  [Authorize(Roles = ReglasNegocio.RolAdministrador)]
  [HttpDelete("{id:int}")]
  public IActionResult Desactivar(int id)
  {
    try
    {
      if (!_service.Desactivar(id))
        return NotFound(new { mensaje = $"No se encontró la categoría con Id {id}" });

      return NoContent();
    }
    catch (InvalidOperationException ex)
    {
      return Conflict(new { mensaje = ex.Message });
    }
  }
}
