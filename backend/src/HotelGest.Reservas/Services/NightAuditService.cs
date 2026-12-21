using HotelGest.Reservas.Data;
using HotelGest.Reservas.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelGest.Reservas.Services;

public sealed record FechoDiaResultDto(
    string data,
    int reservas_expiradas_canceladas,
    int reservas_no_show,
    IReadOnlyList<int> hospedagens_checkout_atrasado,
    int quartos_ocupados,
    int total_quartos,
    double taxa_ocupacao_pct,
    decimal receita_dia,
    decimal adr,
    decimal revpar,
    int chegadas,
    int partidas);

public sealed class NightAuditService
{
    private readonly ReservasDbContext _db;
    private readonly ConfigService _cfg;
    private readonly ReservasService _reservas;
    private readonly AuditService _audit;
    private readonly INotificationService _notif;

    public NightAuditService(
        ReservasDbContext db,
        ConfigService cfg,
        ReservasService reservas,
        AuditService audit,
        INotificationService notif)
    {
        _db = db;
        _cfg = cfg;
        _reservas = reservas;
        _audit = audit;
        _notif = notif;
    }

    public async Task<FechoDiaResultDto> ExecutarFechoDiaAsync(
        DateOnly? dataRef = null,
        DateTime? agoraOverride = null,
        int? idFuncionario = 1,
        int? idUtilizador = null,
        CancellationToken ct = default)
    {
        var dia = dataRef ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var refAgora = agoraOverride ?? DateTime.UtcNow;

        // Idempotência (Secção 0.8.5): se o dia já foi fechado, devolve os indicadores gravados sem duplicar efeitos
        var jaFechado = await _db.FechosDia.AnyAsync(f => f.Data == dia, ct);
        if (jaFechado)
        {
            var existente = await _db.IndicadoresDiarios.AsNoTracking().FirstOrDefaultAsync(i => i.Data == dia, ct);
            if (existente is not null)
            {
                return new FechoDiaResultDto(
                    dia.ToString("yyyy-MM-dd"),
                    0,
                    0,
                    Array.Empty<int>(),
                    existente.QuartosOcupados,
                    existente.TotalQuartos,
                    existente.TaxaOcupacao / 10.0,
                    existente.ReceitaAlojamento,
                    existente.Adr,
                    existente.Revpar,
                    existente.Chegadas,
                    existente.Partidas);
            }
        }

        // 1. Cancela reservas pendentes expiradas
        var expiradas = await _db.Reservas
            .Include(r => r.Cliente)
            .Where(r => r.Estado == "pendente" && r.ExpiraEm != null && r.ExpiraEm <= refAgora)
            .ToListAsync(ct);

        var canceladasExp = 0;
        foreach (var r in expiradas)
        {
            await _reservas.CancelarReservaAsync(r.IdReserva, idFuncionario, refAgora, "Expiração automática do prazo de sinal", idUtilizador, ct: ct);
            await _notif.EnviarAsync("aviso_expiracao_sinal", r.Cliente.Email, r.Idioma, new() { ["codigo"] = r.Codigo }, ct);
            canceladasExp++;
        }

        // 2. Marca no_show para confirmadas não iniciadas após hora limite
        var horaLimStr = await _cfg.GetStringAsync("no_show_hora_limite", ct);
        var p = horaLimStr.Split(':');
        var horaLim = new TimeOnly(int.Parse(p[0]), p.Length > 1 ? int.Parse(p[1]) : 0);
        var limiteHoje = dia.ToDateTime(horaLim, DateTimeKind.Utc);

        var confirmadasAtrasadas = await _db.Reservas
            .Where(r => r.Estado == "confirmada" && r.DataEntrada <= dia)
            .ToListAsync(ct);

        var noShowsMarcados = 0;
        foreach (var r in confirmadasAtrasadas)
        {
            if (r.DataEntrada < dia || refAgora >= limiteHoje)
            {
                await _reservas.MarcarNoShowAsync(r.IdReserva, idFuncionario, idUtilizador, refAgora, ct: ct);
                noShowsMarcados++;
            }
        }

        // 3. Hospedagens activas com check-out atrasado
        var atrasadas = await _db.Hospedagens
            .Include(h => h.Reserva)
            .Where(h => h.Estado == "activa" && h.Reserva != null && h.Reserva.DataSaida < dia)
            .Select(h => h.IdHospedagem)
            .ToListAsync(ct);

        // 4. Indicadores do dia (upsert idempotente)
        var totalQuartos = await _db.Quartos.CountAsync(q => q.Activo, ct);
        var quartosOcupados = await _db.Reservas
            .Where(r => (r.Estado == "em_curso" || r.Estado == "concluida") && r.DataEntrada <= dia && r.DataSaida > dia)
            .Select(r => r.IdQuarto)
            .Distinct()
            .CountAsync(ct);

        var taxaDecimas = totalQuartos > 0 ? (int)Math.Round(quartosOcupados * 1000.0 / totalQuartos) : 0;
        var inicioDia = dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var fimDia = dia.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var receitaDia = await _db.Pagamentos
            .Where(p2 => p2.DataPagamento >= inicioDia && p2.DataPagamento <= fimDia &&
                         p2.Estado == "confirmado" &&
                         (p2.Tipo == "sinal" || p2.Tipo == "final" || p2.Tipo == "penalizacao"))
            .SumAsync(p2 => (decimal?)p2.Valor, ct) ?? 0m;

        var adr = quartosOcupados > 0 ? Math.Round(receitaDia / quartosOcupados, 0, MidpointRounding.AwayFromZero) : 0m;
        var revpar = totalQuartos > 0 ? Math.Round(receitaDia / totalQuartos, 0, MidpointRounding.AwayFromZero) : 0m;

        var chegadas = await _db.Reservas.CountAsync(r => r.DataEntrada == dia && r.Estado != "cancelada", ct);
        var partidas = await _db.Reservas.CountAsync(r => r.DataSaida == dia && (r.Estado == "em_curso" || r.Estado == "concluida"), ct);
        var totalNoShows = await _db.Reservas.CountAsync(r => r.DataEntrada == dia && r.Estado == "no_show", ct);
        var totalCancel = await _db.Reservas.CountAsync(r => r.DataCancelamento >= inicioDia && r.DataCancelamento <= fimDia && r.Estado == "cancelada", ct);

        var ind = await _db.IndicadoresDiarios.FirstOrDefaultAsync(i => i.Data == dia, ct);
        if (ind is null)
        {
            ind = new IndicadorDiario { Data = dia };
            _db.IndicadoresDiarios.Add(ind);
        }
        ind.QuartosOcupados = quartosOcupados;
        ind.TotalQuartos = totalQuartos;
        ind.TaxaOcupacao = taxaDecimas;
        ind.ReceitaAlojamento = receitaDia;
        ind.Adr = adr;
        ind.Revpar = revpar;
        ind.Chegadas = chegadas;
        ind.Partidas = partidas;
        ind.NoShows = totalNoShows;
        ind.Cancelamentos = totalCancel;

        if (!jaFechado)
        {
            _db.FechosDia.Add(new FechoDia
            {
                Data = dia,
                ExecutadoEm = DateTime.UtcNow,
                IdUtilizador = idUtilizador
            });
        }

        _audit.Registar(idUtilizador, "auditoria.fecho_dia", "indicador_diario", null,
            depois: new { data = dia, canceladas_expiradas = canceladasExp, no_shows_marcados = noShowsMarcados, taxa_ocupacao_pct = taxaDecimas / 10.0, adr, revpar });
        await _db.SaveChangesAsync(ct);

        return new FechoDiaResultDto(
            dia.ToString("yyyy-MM-dd"),
            canceladasExp,
            noShowsMarcados,
            atrasadas,
            quartosOcupados,
            totalQuartos,
            taxaDecimas / 10.0,
            receitaDia,
            adr,
            revpar,
            chegadas,
            partidas);
    }
}
