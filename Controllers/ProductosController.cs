using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Warmth_API.DTOs.Productos;
using Warmth_API.Models;
using Warmth_API.Services;

namespace Warmth_API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductosController : ControllerBase
{
  private readonly IProductoService _service;

  public ProductosController(IProductoService service)
  {
    _service = service;
  }

  // GET - Catálogo público, filtros opcionales: /productos?categoriaId=1&buscar=senn
  [AllowAnonymous]
  [HttpGet]
  public IActionResult ObtenerCatalogo(int? categoriaId, string? buscar)
  {
    return Ok(_service.ObtenerCatalogo(categoriaId, buscar));
  }

  // GET - Detalle público (404 si está inactivo)
  [AllowAnonymous]
  [HttpGet("{id:int}")]
  public IActionResult ObtenerPorId(int id)
  {
    var producto = _service.ObtenerPorId(id, soloActivos: true);

    if (producto == null)
      return NotFound(new { mensaje = $"No se encontró el producto con Id {id}" });

    return Ok(producto);
  }

  // POST - Crear producto
  [Authorize(Roles = ReglasNegocio.RolAdministrador)]
  [HttpPost]
  public IActionResult Agregar(Producto nuevo)
  {
    try
    {
      var creado = _service.Agregar(nuevo);
      return CreatedAtAction(nameof(ObtenerPorId), new { id = creado.Id }, creado);
    }
    catch (ArgumentException ex)
    {
      return BadRequest(new { mensaje = ex.Message });
    }
  }

  // PUT - Actualizar; "activo" y "destacado" obligatorios, "stock" se ignora (usar PATCH /stock)
  [Authorize(Roles = ReglasNegocio.RolAdministrador)]
  [HttpPut("{id:int}")]
  public IActionResult Actualizar(int id, ActualizarProductoDto dto)
  {
    var actualizado = new Producto
    {
      Nombre = dto.Nombre,
      Descripcion = dto.Descripcion,
      Precio = dto.Precio,
      ImagenUrl = dto.ImagenUrl,
      CategoriaId = dto.CategoriaId,
      Activo = dto.Activo!.Value,       // [Required] ya garantizó que vienen
      Destacado = dto.Destacado!.Value
    };

    try
    {
      if (!_service.Actualizar(id, actualizado))
        return NotFound(new { mensaje = $"No se encontró el producto con Id {id}" });

      return NoContent();
    }
    catch (ArgumentException ex)
    {
      return BadRequest(new { mensaje = ex.Message });
    }
  }

  // PATCH - Ajustar stock de forma relativa: { "ajuste": 5 } suma, { "ajuste": -2 } resta
  [Authorize(Roles = ReglasNegocio.RolAdministrador)]
  [HttpPatch("{id:int}/stock")]
  public IActionResult AjustarStock(int id, AjustarStockDto dto)
  {
    try
    {
      var stock = _service.AjustarStock(id, dto.Ajuste);
      if (stock == null)
        return NotFound(new { mensaje = $"No se encontró el producto con Id {id}" });

      return Ok(new StockDto { Id = id, Stock = stock.Value });
    }
    catch (ArgumentException ex)
    {
      return BadRequest(new { mensaje = ex.Message });
    }
  }

  // DELETE - Desactivar (no borra)
  [Authorize(Roles = ReglasNegocio.RolAdministrador)]
  [HttpDelete("{id:int}")]
  public IActionResult Desactivar(int id)
  {
    if (!_service.Desactivar(id))
      return NotFound(new { mensaje = $"No se encontró el producto con Id {id}" });

    return NoContent();
  }
}
