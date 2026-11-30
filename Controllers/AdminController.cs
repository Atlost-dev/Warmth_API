using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Warmth_API.DTOs.Admin;
using Warmth_API.DTOs.Pedidos;
using Warmth_API.Models;
using Warmth_API.Services;

namespace Warmth_API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = ReglasNegocio.RolAdministrador)]
public class AdminController : ControllerBase
{
    private readonly IPedidoService _pedidoService;
    private readonly IProductoService _productoService;
    private readonly ICategoriaService _categoriaService;

    public AdminController(
        IPedidoService pedidoService,
        IProductoService productoService,
        ICategoriaService categoriaService)
    {
        _pedidoService = pedidoService;
        _productoService = productoService;
        _categoriaService = categoriaService;
    }

    [HttpGet("resumen")]
    public ActionResult<ResumenDto> ObtenerResumen()
    {
        return Ok(_pedidoService.ObtenerResumen());
    }

    // GET - Todos los productos (activos e inactivos) para el panel
    [HttpGet("productos")]
    public IActionResult ObtenerProductos()
    {
        return Ok(_productoService.ObtenerTodos());
    }

    [HttpGet("categorias")]
    public ActionResult<List<Categoria>> ObtenerCategorias()
    {
        return Ok(_categoriaService.ObtenerTodas());
    }

    [HttpGet("pedidos")]
    public ActionResult<List<PedidoDto>> ObtenerPedidos([FromQuery] string? estado)
    {
        return Ok(_pedidoService.ObtenerTodos(estado));
    }

    [HttpPut("pedidos/{id:int}/estado")]
    public ActionResult<PedidoDto> ActualizarEstadoPedido(int id, ActualizarEstadoDto datos)
    {
        try
        {
            var pedido = _pedidoService.ActualizarEstado(id, datos.Estado);

            if (pedido is null)
                return NotFound(new { mensaje = $"No se encontró el pedido con Id {id}" });

            return Ok(pedido);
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
}
