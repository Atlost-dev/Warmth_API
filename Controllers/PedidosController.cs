using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Warmth_API.DTOs.Pedidos;
using Warmth_API.Services;

namespace Warmth_API.Controllers;

[ApiController]
[Route("api/pedidos")]
[Authorize]
public class PedidosController : ControllerBase
{
    private readonly IPedidoService _service;

    public PedidosController(IPedidoService service)
    {
        _service = service;
    }

    [HttpGet]
    public ActionResult<List<PedidoDto>> ObtenerHistorial()
    {
        if (!TryObtenerUsuarioId(out int usuarioId))
            return Unauthorized();

        return Ok(_service.ObtenerPorUsuario(usuarioId));
    }

    [HttpGet("{id:int}")]
    public ActionResult<PedidoDto> ObtenerPorId(int id)
    {
        if (!TryObtenerUsuarioId(out int usuarioId))
            return Unauthorized();

        var pedido = _service.ObtenerPorIdYUsuario(id, usuarioId);

        if (pedido is null)
            return NotFound();

        return Ok(pedido);
    }

    private bool TryObtenerUsuarioId(out int usuarioId)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out usuarioId)
            && usuarioId > 0;
    }
}