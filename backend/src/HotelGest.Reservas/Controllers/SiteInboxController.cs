using System.Security.Claims;
using System.Text;
using HotelGest.Core.Exceptions;
using HotelGest.Reservas.Data;
using HotelGest.Reservas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelGest.Reservas.Controllers;

public sealed record InboxEstadoPatchDto(string estado, string? notas_internas);

[ApiController]
[Route("api/reservas/site-inbox")]
[Tags("Caixa de Entrada do Site")]
public sealed class SiteInboxController : ControllerBase
{
    private readonly ReservasDbContext _db;
    private readonly AuditService _audit;

    private static readonly Dictionary<string, Dictionary<string, string[]>> Transicoes = new()
    {
        ["jool"] = new()
        {
            ["nova"] = ["confirmada", "cancelada"],
            ["confirmada"] = ["em_preparacao", "cancelada"],
            ["em_preparacao"] = ["pronta", "cancelada"],
            ["pronta"] = ["entregue", "cancelada"],
            ["entregue"] = [],
            ["cancelada"] = []
        },
        ["boutique"] = new()
        {
            ["nova"] = ["confirmada", "cancelada"],
            ["confirmada"] = ["realizada", "nao_compareceu", "cancelada"],
            ["realizada"] = [],
            ["nao_compareceu"] = [],
            ["cancelada"] = []
        },
        ["viagens"] = new()
        {
            ["novo"] = ["em_contacto", "cancelado"],
            ["em_contacto"] = ["proposta_enviada", "cancelado"],
            ["proposta_enviada"] = ["fechado", "cancelado"],
            ["fechado"] = [],
            ["cancelado"] = []
        },
        ["eventos"] = new()
        {
            ["novo"] = ["em_analise", "cancelado"],
            ["em_analise"] = ["proposta_enviada", "cancelado"],
            ["proposta_enviada"] = ["confirmado", "cancelado"],
            ["confirmado"] = [],
            ["cancelado"] = []
        }
    };

    public SiteInboxController(ReservasDbContext db, AuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    private int? IdUtilizador =>
        int.TryParse(User.FindFirstValue("id_utilizador"), out var id) ? id : null;

    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("resumo")]
    public async Task<IActionResult> Resumo(CancellationToken ct)
    {
        var contacto = await _db.MensagensContacto.CountAsync(m => !m.Lida, ct);
        var newsletter = await _db.Newsletters.CountAsync(ct);
        var jool = await _db.JoolEncomendas.CountAsync(x => x.Estado == "nova", ct);
        var boutique = await _db.BoutiqueMarcacoes.CountAsync(x => x.Estado == "nova", ct);
        var viagens = await _db.ViagensPedidos.CountAsync(x => x.Estado == "novo", ct);
        var eventos = await _db.EventoPedidos.CountAsync(x => x.Estado == "novo", ct);

        return Ok(new
        {
            contacto_nao_lidas = contacto,
            newsletter_total = newsletter,
            jool_novas = jool,
            boutique_novas = boutique,
            viagens_novos = viagens,
            eventos_novos = eventos,
            total_por_tratar = contacto + jool + boutique + viagens + eventos
        });
    }

    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("{tab}")]
    public async Task<IActionResult> Listar(
        string tab,
        [FromQuery] string? estado,
        [FromQuery] DateOnly? data_inicio,
        [FromQuery] DateOnly? data_fim,
        CancellationToken ct = default)
    {
        var dtIni = data_inicio?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dtFim = data_fim?.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        return tab.ToLowerInvariant() switch
        {
            "contacto" => Ok(await _db.MensagensContacto.AsNoTracking()
                .Where(x => (!dtIni.HasValue || x.Data >= dtIni) && (!dtFim.HasValue || x.Data <= dtFim))
                .OrderByDescending(x => x.Data)
                .Select(x => new { x.Id, x.Nome, x.Email, x.Assunto, x.Mensagem, x.Data, estado = x.Lida ? "lida" : "nova" })
                .ToListAsync(ct)),

            "newsletter" => Ok(await _db.Newsletters.AsNoTracking()
                .Where(x => (!dtIni.HasValue || x.Data >= dtIni) && (!dtFim.HasValue || x.Data <= dtFim))
                .OrderByDescending(x => x.Data)
                .Select(x => new { x.Id, x.Email, x.Consentimento, x.Data })
                .ToListAsync(ct)),

            "jool" => Ok(await _db.JoolEncomendas.AsNoTracking()
                .Include(x => x.Itens).ThenInclude(i => i.Produto)
                .Where(x => (string.IsNullOrWhiteSpace(estado) || x.Estado == estado)
                         && (!dtIni.HasValue || x.DataCriacao >= dtIni)
                         && (!dtFim.HasValue || x.DataCriacao <= dtFim))
                .OrderByDescending(x => x.DataCriacao)
                .Select(x => new
                {
                    id = x.IdEncomenda,
                    x.Codigo,
                    x.Nome,
                    x.Telefone,
                    x.Email,
                    x.TipoEntrega,
                    x.Morada,
                    x.DataPretendida,
                    x.MensagemCartao,
                    x.Estado,
                    x.Total,
                    notas_internas = x.ObservacoesInternas,
                    x.DataCriacao,
                    itens = x.Itens.Select(i => new { i.Produto.NomePt, i.Quantidade, i.PrecoUnitario })
                })
                .ToListAsync(ct)),

            "boutique" => Ok(await _db.BoutiqueMarcacoes.AsNoTracking()
                .Where(x => (string.IsNullOrWhiteSpace(estado) || x.Estado == estado)
                         && (!dtIni.HasValue || x.DataCriacao >= dtIni)
                         && (!dtFim.HasValue || x.DataCriacao <= dtFim))
                .OrderByDescending(x => x.DataCriacao)
                .Select(x => new
                {
                    id = x.IdMarcacao,
                    x.Codigo,
                    x.Nome,
                    x.Telefone,
                    x.Email,
                    x.DataHora,
                    x.NPessoas,
                    x.Tipo,
                    x.Estado,
                    notas_internas = x.ObservacoesInternas,
                    x.DataCriacao
                })
                .ToListAsync(ct)),

            "viagens" => Ok(await _db.ViagensPedidos.AsNoTracking()
                .Where(x => (string.IsNullOrWhiteSpace(estado) || x.Estado == estado)
                         && (!dtIni.HasValue || x.DataCriacao >= dtIni)
                         && (!dtFim.HasValue || x.DataCriacao <= dtFim))
                .OrderByDescending(x => x.DataCriacao)
                .Select(x => new
                {
                    id = x.IdPedido,
                    x.Codigo,
                    x.Nome,
                    x.Telefone,
                    x.Email,
                    x.ServicosJson,
                    x.Destino,
                    x.DataPartida,
                    x.DataRegresso,
                    x.NViajantes,
                    x.OrcamentoAproximado,
                    x.Mensagem,
                    x.Estado,
                    x.NotasInternas,
                    x.DataCriacao
                })
                .ToListAsync(ct)),

            "eventos" => Ok(await _db.EventoPedidos.AsNoTracking()
                .Include(x => x.Sala)
                .Where(x => (string.IsNullOrWhiteSpace(estado) || x.Estado == estado)
                         && (!dtIni.HasValue || x.DataCriacao >= dtIni)
                         && (!dtFim.HasValue || x.DataCriacao <= dtFim))
                .OrderByDescending(x => x.DataCriacao)
                .Select(x => new
                {
                    id = x.IdPedido,
                    x.Codigo,
                    x.Nome,
                    x.Empresa,
                    x.Telefone,
                    x.Email,
                    x.TipoEvento,
                    sala_nome = x.Sala != null ? x.Sala.Nome : null,
                    x.DataEvento,
                    x.HoraInicio,
                    x.HoraFim,
                    x.NPessoas,
                    x.ServicosJson,
                    x.Mensagem,
                    x.Estado,
                    x.NotasInternas,
                    x.DataCriacao
                })
                .ToListAsync(ct)),

            _ => BadRequest(new { detail = "Separador inválido." })
        };
    }

    [Authorize(Roles = "recepcionista,gestor")]
    [HttpPatch("{tab}/{id:int}/estado")]
    public async Task<IActionResult> MudarEstado(
        string tab,
        int id,
        [FromBody] InboxEstadoPatchDto dto,
        CancellationToken ct)
    {
        var tabNorm = tab.ToLowerInvariant();
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

        switch (tabNorm)
        {
            case "contacto":
            {
                var m = await _db.MensagensContacto.FirstOrDefaultAsync(x => x.Id == id, ct)
                    ?? throw new DomainException(404, "Mensagem não encontrada.");
                m.Lida = dto.estado == "lida";
                _audit.Registar(IdUtilizador, "inbox.contacto_estado", "mensagem_contacto", id, null, new { m.Lida }, ip);
                await _db.SaveChangesAsync(ct);
                return Ok(new { id = m.Id, estado = m.Lida ? "lida" : "nova" });
            }
            case "jool":
            {
                var e = await _db.JoolEncomendas.FirstOrDefaultAsync(x => x.IdEncomenda == id, ct)
                    ?? throw new DomainException(404, "Encomenda não encontrada.");
                ValidarTransicao("jool", e.Estado, dto.estado);
                var antes = new { e.Estado };
                e.Estado = dto.estado;
                if (dto.notas_internas is not null) e.ObservacoesInternas = dto.notas_internas;
                _audit.Registar(IdUtilizador, "inbox.jool_estado", "jool_encomenda", id, antes, new { e.Estado, dto.notas_internas }, ip);
                await _db.SaveChangesAsync(ct);
                return Ok(new { id = e.IdEncomenda, estado = e.Estado });
            }
            case "boutique":
            {
                var b = await _db.BoutiqueMarcacoes.FirstOrDefaultAsync(x => x.IdMarcacao == id, ct)
                    ?? throw new DomainException(404, "Marcação não encontrada.");
                ValidarTransicao("boutique", b.Estado, dto.estado);
                var antes = new { b.Estado };
                b.Estado = dto.estado;
                if (dto.notas_internas is not null) b.ObservacoesInternas = dto.notas_internas;
                _audit.Registar(IdUtilizador, "inbox.boutique_estado", "boutique_marcacao", id, antes, new { b.Estado, dto.notas_internas }, ip);
                await _db.SaveChangesAsync(ct);
                return Ok(new { id = b.IdMarcacao, estado = b.Estado });
            }
            case "viagens":
            {
                var v = await _db.ViagensPedidos.FirstOrDefaultAsync(x => x.IdPedido == id, ct)
                    ?? throw new DomainException(404, "Pedido de viagem não encontrado.");
                ValidarTransicao("viagens", v.Estado, dto.estado);
                var antes = new { v.Estado };
                v.Estado = dto.estado;
                if (dto.notas_internas is not null) v.NotasInternas = dto.notas_internas;
                _audit.Registar(IdUtilizador, "inbox.viagem_estado", "viagem_pedido", id, antes, new { v.Estado, dto.notas_internas }, ip);
                await _db.SaveChangesAsync(ct);
                return Ok(new { id = v.IdPedido, estado = v.Estado });
            }
            case "eventos":
            {
                var ev = await _db.EventoPedidos.FirstOrDefaultAsync(x => x.IdPedido == id, ct)
                    ?? throw new DomainException(404, "Pedido de evento não encontrado.");
                ValidarTransicao("eventos", ev.Estado, dto.estado);
                var antes = new { ev.Estado };
                ev.Estado = dto.estado;
                if (dto.notas_internas is not null) ev.NotasInternas = dto.notas_internas;
                _audit.Registar(IdUtilizador, "inbox.evento_estado", "evento_pedido", id, antes, new { ev.Estado, dto.notas_internas }, ip);
                await _db.SaveChangesAsync(ct);
                return Ok(new { id = ev.IdPedido, estado = ev.Estado });
            }
            default:
                throw new DomainException(400, "Separador inválido.");
        }
    }

    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("{tab}/csv")]
    public async Task<IActionResult> ExportarCsv(string tab, CancellationToken ct)
    {
        var sb = new StringBuilder();
        switch (tab.ToLowerInvariant())
        {
            case "jool":
                sb.AppendLine("Codigo;Nome;Telefone;Email;Entrega;DataPretendida;Total;Estado");
                foreach (var x in await _db.JoolEncomendas.AsNoTracking().OrderByDescending(x => x.DataCriacao).ToListAsync(ct))
                    sb.AppendLine($"{x.Codigo};{x.Nome};{x.Telefone};{x.Email};{x.TipoEntrega};{x.DataPretendida};{x.Total};{x.Estado}");
                break;
            case "boutique":
                sb.AppendLine("Codigo;Nome;Telefone;Email;DataHora;Pessoas;Tipo;Estado");
                foreach (var x in await _db.BoutiqueMarcacoes.AsNoTracking().OrderByDescending(x => x.DataCriacao).ToListAsync(ct))
                    sb.AppendLine($"{x.Codigo};{x.Nome};{x.Telefone};{x.Email};{x.DataHora:yyyy-MM-dd HH:mm};{x.NPessoas};{x.Tipo};{x.Estado}");
                break;
            case "viagens":
                sb.AppendLine("Codigo;Nome;Telefone;Email;Destino;Viajantes;Estado");
                foreach (var x in await _db.ViagensPedidos.AsNoTracking().OrderByDescending(x => x.DataCriacao).ToListAsync(ct))
                    sb.AppendLine($"{x.Codigo};{x.Nome};{x.Telefone};{x.Email};{x.Destino};{x.NViajantes};{x.Estado}");
                break;
            case "eventos":
                sb.AppendLine("Codigo;Nome;Empresa;Telefone;Email;Tipo;Data;Pessoas;Estado");
                foreach (var x in await _db.EventoPedidos.AsNoTracking().OrderByDescending(x => x.DataCriacao).ToListAsync(ct))
                    sb.AppendLine($"{x.Codigo};{x.Nome};{x.Empresa};{x.Telefone};{x.Email};{x.TipoEvento};{x.DataEvento};{x.NPessoas};{x.Estado}");
                break;
            case "newsletter":
                sb.AppendLine("Email;Consentimento;Data");
                foreach (var x in await _db.Newsletters.AsNoTracking().OrderByDescending(x => x.Data).ToListAsync(ct))
                    sb.AppendLine($"{x.Email};{x.Consentimento};{x.Data:yyyy-MM-dd HH:mm}");
                break;
            default:
                sb.AppendLine("Nome;Email;Assunto;Data;Lida");
                foreach (var x in await _db.MensagensContacto.AsNoTracking().OrderByDescending(x => x.Data).ToListAsync(ct))
                    sb.AppendLine($"{x.Nome};{x.Email};{x.Assunto};{x.Data:yyyy-MM-dd HH:mm};{x.Lida}");
                break;
        }
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv; charset=utf-8", $"inbox-{tab}.csv");
    }

    private static void ValidarTransicao(string tipo, string atual, string novo)
    {
        if (!Transicoes.TryGetValue(tipo, out var mapa) || !mapa.TryGetValue(atual, out var permitidos) || !permitidos.Contains(novo))
            throw new DomainException(400, $"Transição inválida em '{tipo}': '{atual}' -> '{novo}'.");
    }
}
