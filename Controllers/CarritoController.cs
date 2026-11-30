using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Warmth_API.DTOs.Carrito;
using Warmth_API.Services;

namespace Warmth_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CarritoController : ControllerBase
{
  private readonly ICarritoService _service;

  public CarritoController(ICarritoService service)
  {
    _service = service;
  }

  // GET - Obtener el carrito actual con sus ítems y totales
  [HttpGet]
  public IActionResult Obtener()
  {
    var carrito = _service.Obtener(User.ObtenerUsuarioId());
    return Ok(carrito);
  }

  // POST - Agregar un producto al carrito (suma cantidad si ya existe)
  [HttpPost("items")]
  public IActionResult AgregarItem(AgregarItemDto dto)
  {
    try
    {
      var carrito = _service.AgregarItem(User.ObtenerUsuarioId(), dto);
      if (carrito == null)
        return NotFound(new { mensaje = "No se encontró el producto." });

      return Ok(carrito);
    }
    catch (ArgumentException ex)
    {
      return BadRequest(new { mensaje = ex.Message });
    }
  }

  // PUT - Modificar la cantidad de un ítem del carrito
  [HttpPut("items/{id}")]
  public IActionResult ActualizarCantidad(int id, ActualizarCantidadDto dto)
  {
    try
    {
      var carrito = _service.ActualizarCantidad(User.ObtenerUsuarioId(), id, dto.Cantidad);
      if (carrito == null)
        return NotFound(new { mensaje = "No se encontró el producto en tu carrito." });

      return Ok(carrito);
    }
    catch (ArgumentException ex)
    {
      return BadRequest(new { mensaje = ex.Message });
    }
  }

  // DELETE - Eliminar un ítem del carrito
  [HttpDelete("items/{id}")]
  public IActionResult EliminarItem(int id)
  {
    var carrito = _service.EliminarItem(User.ObtenerUsuarioId(), id);
    if (carrito == null)
      return NotFound(new { mensaje = "No se encontró el producto en tu carrito." });

    return Ok(carrito);
  }
}