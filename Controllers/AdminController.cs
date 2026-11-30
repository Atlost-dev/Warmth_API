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

    public AdminController(IPedidoService pedidoService)
    {
        _pedidoService = pedidoService;
    }

    [HttpGet("resumen")]
    public ActionResult<ResumenDto> ObtenerResumen()
    {
        return Ok(_pedidoService.ObtenerResumen());
    }
}
