using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Warmth_API.Models;
using Warmth_API.Services;

namespace Warmth_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DireccionesController : ControllerBase
{
    private readonly IDireccionService _service;

    public DireccionesController(IDireccionService service)
    {
        _service = service;
    }

    //GET - Direcciones del usuario autenticado (la predeterminada primero)
    [HttpGet]
    public IActionResult ObtenerTodas()
    {
        var direcciones =
        _service.ObtenerDelUsuario(User.ObtenerUsuarioId());
        return Ok(direcciones);
    }

    //POST - Registrar una nueva direccion de envio
    [HttpPost]
    public IActionResult Agregar(Direccion direccion)
    {
        try
        {
            var creada = _service.Agregar(User.ObtenerUsuarioId(), direccion);
                return CreatedAtAction(nameof(ObtenerTodas), creada);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensaje = ex.Message});
        }
    }

    //PUT - Actualizar una direccion propia
    [HttpPut("{id}")]
    public IActionResult Actualizar(int id, Direccion direccion)
    {
        try
        {
            var actualizada = _service.Actualizar(User.ObtenerUsuarioId(), id, direccion);
                if(!actualizada)
                    return NotFound(new { mensaje = "No se encontró la dirección."});

                return NoContent();
        }
        catch(ArgumentException ex)
        {
            return BadRequest(new { mensaje = ex.Message});
        }
    }

    //DELETE - Eliminar una direccion propia
    [HttpDelete("{id}")]
    public IActionResult Eliminar(int id)
    {
        var eliminada = _service.Eliminar(User.ObtenerUsuarioId(), id);
            if(!eliminada)
                return NotFound(new { mensaje = "No se encontrí la dirección."});
            
            return NoContent();
    }
}