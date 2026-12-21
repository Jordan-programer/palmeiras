using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace HotelGest.Housekeeping.Controllers;

[ApiController]
[Route("api/housekeeping")]
[Tags("M3 - Housekeeping e Manutenção (Em desenvolvimento)")]
public sealed class HousekeepingStatusController : ControllerBase
{
    [HttpGet("status")]
    [Authorize(Roles = "administrador,governanta,limpeza,tecnico_manutencao")]
    public IActionResult Status() => Ok(new
    {
        modulo = "housekeeping",
        estado = "em_desenvolvimento",
        mensagem = "Módulo M3 (Housekeeping e Manutenção) em desenvolvimento por outro membro do grupo."
    });
}
