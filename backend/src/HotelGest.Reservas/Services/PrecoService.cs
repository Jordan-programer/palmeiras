using HotelGest.Core.Exceptions;
using HotelGest.Reservas.Data;
using Microsoft.EntityFrameworkCore;

namespace HotelGest.Reservas.Services;

public sealed record NoiteDetalheDto(string data, string epoca, decimal preco);

public sealed record PrecoDetalhadoDto(
    IReadOnlyList<NoiteDetalheDto> noites,
    decimal subtotal_alojamento,
    decimal suplemento_extra,
    int desconto_percentagem,
    decimal desconto_valor,
    decimal taxa_servico,
    int iva_percentagem,
    decimal iva_incluido,
    decimal total);

public sealed class PrecoService
{
    private readonly ReservasDbContext _db;
    private readonly ConfigService _cfg;

    public PrecoService(ReservasDbContext db, ConfigService cfg)
    {
        _db = db;
        _cfg = cfg;
    }

    public async Task<(decimal Preco, string Epoca)> ObterPrecoNoiteAsync(int idTipo, DateOnly dia, CancellationToken ct = default)
    {
        var tarifas = await _db.Tarifas
            .AsNoTracking()
            .Where(t => t.IdTipo == idTipo && t.DataInicio <= dia && t.DataFim >= dia)
            .ToListAsync(ct);

        if (tarifas.Count > 0)
        {
            var escolhida = tarifas
                .OrderByDescending(t => t.Epoca == "alta" ? 1 : 0)
                .ThenByDescending(t => t.IdTarifa)
                .First();
            return (escolhida.PrecoNoite, escolhida.Epoca);
        }

        var fallback = await _db.Tarifas
            .AsNoTracking()
            .Where(t => t.IdTipo == idTipo)
            .OrderBy(t => t.IdTarifa)
            .FirstOrDefaultAsync(ct);

        if (fallback is null)
            throw new DomainException(400, "Não existe tarifa configurada para este tipo de suíte.");

        return (fallback.PrecoNoite, fallback.Epoca);
    }

    public async Task<PrecoDetalhadoDto> CalcularPrecoDetalhadoAsync(
        int idTipo,
        DateOnly dataEntrada,
        DateOnly dataSaida,
        int descontoPercentagem = 0,
        int hospedesExtra = 0,
        CancellationToken ct = default)
    {
        if (dataSaida <= dataEntrada)
            throw new DomainException(400, "A data de saída deve ser posterior à data de entrada.");

        var noites = new List<NoiteDetalheDto>();
        decimal subtotal = 0;
        for (var dia = dataEntrada; dia < dataSaida; dia = dia.AddDays(1))
        {
            var (preco, epoca) = await ObterPrecoNoiteAsync(idTipo, dia, ct);
            noites.Add(new NoiteDetalheDto(dia.ToString("yyyy-MM-dd"), epoca, preco));
            subtotal += preco;
        }

        var taxaExtraNoite = await _cfg.GetIntAsync("hospede_extra_taxa", ct);
        decimal suplementoExtra = Math.Max(0, hospedesExtra) * taxaExtraNoite * noites.Count;

        var baseTrib = subtotal + suplementoExtra;
        var descValor = Math.Round(baseTrib * Math.Max(0, descontoPercentagem) / 100m, 0, MidpointRounding.AwayFromZero);
        var aposDesc = Math.Max(0m, baseTrib - descValor);

        var ivaPct = await _cfg.GetIntAsync("iva_percentagem", ct);
        var servicoPct = await _cfg.GetIntAsync("taxa_servico_percentagem", ct);
        var taxaServico = Math.Round(aposDesc * servicoPct / 100m, 0, MidpointRounding.AwayFromZero);
        var ivaIncluido = ivaPct > 0
            ? Math.Round(aposDesc * ivaPct / (100m + ivaPct), 0, MidpointRounding.AwayFromZero)
            : 0m;

        var total = aposDesc + taxaServico;
        return new PrecoDetalhadoDto(
            noites, subtotal, suplementoExtra, descontoPercentagem, descValor, taxaServico, ivaPct, ivaIncluido, total);
    }
}
