using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Warmth_API.DTOs.Admin;
using Warmth_API.Services;

namespace Warmth_API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = ReglasNegocio.RolAdministrador)]
public class AdminController : ControllerBase
{
    private readonly IPedidoService _pedidoService;
    private readonly IProductoService _productoService;

    public AdminController(IPedidoService pedidoService, IProductoService productoService)
    {
        _pedidoService = pedidoService;
        _productoService = productoService;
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
}
