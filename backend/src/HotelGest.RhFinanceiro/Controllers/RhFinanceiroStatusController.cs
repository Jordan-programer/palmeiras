using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace HotelGest.RhFinanceiro.Controllers;

[ApiController]
[Route("api/rh-financeiro")]
[Tags("M4 - Recursos Humanos e Financeiro (Em desenvolvimento)")]
public sealed class RhFinanceiroStatusController : ControllerBase
{
    [HttpGet("status")]
    [Authorize(Roles = "administrador,gestor_rh,contabilista")]
    public IActionResult Status() => Ok(new
    {
        modulo = "rh-financeiro",
        estado = "em_desenvolvimento",
        mensagem = "Módulo M4 (Recursos Humanos e Financeiro) em desenvolvimento por outro membro do grupo."
    });
}
