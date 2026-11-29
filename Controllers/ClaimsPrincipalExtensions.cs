using System.Security.Claims;

namespace Warmth_API.Controllers;

public static class ClaimsPrincipalExtensions
{
    //El id siempre sale del token JWT, nunca del cuerpo ni de la URL
    public static int ObtenerUsuarioId(this ClaimsPrincipal user)
    {
        var valor = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(valor, out var usuarioId))
            throw new UnauthorizedAccessException("Token sin identificador de usuario válido.");

            return usuarioId;
    }
}