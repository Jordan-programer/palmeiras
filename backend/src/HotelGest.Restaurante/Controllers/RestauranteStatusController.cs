using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace HotelGest.Restaurante.Controllers;

[ApiController]
[Route("api/restaurante")]
[Tags("M2 - Restaurante e Serviços (Em desenvolvimento)")]
public sealed class RestauranteStatusController : ControllerBase
{
    [HttpGet("status")]
    [Authorize(Roles = "administrador,empregado_mesa,cozinha")]
    public IActionResult Status() => Ok(new
    {
        modulo = "restaurante",
        estado = "em_desenvolvimento",
        mensagem = "Módulo M2 (Restaurante e Serviços) em desenvolvimento por outro membro do grupo."
    });
}
