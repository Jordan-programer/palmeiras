using HotelGest.Core.Contracts;
using HotelGest.Reservas.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace HotelGest.Reservas.Controllers;

[ApiController]
[Route("api/reservas/integracao")]
[Tags("Integração M1")]
public sealed class IntegracaoReservasController : ControllerBase
{
    private readonly IReservasIntegracao _integracao;

    public IntegracaoReservasController(IReservasIntegracao integracao) => _integracao = integracao;

    private int IdUtilizador => int.TryParse(User.FindFirst("id_utilizador")?.Value, out var id) ? id : 0;

    [Authorize(Roles = "recepcionista,gestor,administrador,governanta,limpeza,tecnico_manutencao")]
    [HttpGet("quartos/{id_quarto:int}")]
    public async Task<IActionResult> ObterQuarto(int id_quarto, CancellationToken ct)
    {
        var q = await _integracao.ObterQuartoAsync(id_quarto, ct);
        return q is null ? NotFound(new { detail = "Quarto não encontrado." }) : Ok(q);
    }

    [Authorize(Roles = "governanta,limpeza,tecnico_manutencao,administrador")]
    [HttpPatch("quartos/{id_quarto:int}/estado")]
    public async Task<IActionResult> AlterarEstadoQuarto(int id_quarto, [FromBody] QuartoEstadoPatchDto dto, CancellationToken ct)
        => Ok(await _integracao.AlterarEstadoQuartoAsync(id_quarto, dto.estado, origemM3: true, IdUtilizador, ct));

    [Authorize(Roles = "recepcionista,gestor,administrador,empregado_mesa,cozinha")]
    [HttpGet("hospedagens/activa")]
    public async Task<IActionResult> HospedagemActiva([FromQuery] int quarto, CancellationToken ct)
    {
        var h = await _integracao.ObterHospedagemActivaAsync(quarto, ct);
        return h is null ? NotFound(new { detail = "Não existe hospedagem activa para este quarto." }) : Ok(h);
    }

    [Authorize(Roles = "recepcionista,gestor,administrador,contabilista,gestor_rh")]
    [HttpGet("hospedagens/{id_hospedagem:int}/conta-alojamento")]
    public async Task<IActionResult> ContaAlojamento(int id_hospedagem, CancellationToken ct)
        => Ok(await _integracao.CalcularContaAlojamentoAsync(id_hospedagem, ct));
}
