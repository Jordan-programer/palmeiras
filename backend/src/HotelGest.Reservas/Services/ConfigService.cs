using HotelGest.Reservas.Data;
using HotelGest.Reservas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace HotelGest.Reservas.Services;

public sealed class ConfigService
{
    public static readonly (string Chave, string Valor, string Descricao, string Tipo)[] Defaults =
    [
        ("hora_checkin", "14:00", "Hora padrão de check-in", "time"),
        ("hora_checkout", "12:00", "Hora padrão de check-out", "time"),
        ("checkin_antecipado_taxa", "50", "Taxa (%) da diária para check-in antecipado (10:00–14:00)", "int"),
        ("checkin_antecipado_antes_10_taxa", "100", "Taxa (%) da diária para check-in antes das 10:00", "int"),
        ("checkout_tardio_taxa", "50", "Taxa (%) da diária para check-out tardio até às 18:00", "int"),
        ("checkout_tardio_apos_18_taxa", "100", "Taxa (%) da diária para check-out após as 18:00", "int"),
        ("sinal_percentagem", "30", "Percentagem (%) do sinal exigido para confirmar reservas online", "int"),
        ("pendente_expira_horas", "24", "Horas até expirar uma reserva online pendente sem sinal", "int"),
        ("cancelamento_gratuito_horas", "48", "Horas antes da entrada para cancelamento sem encargos", "int"),
        ("cancelamento_tardio_penalizacao", "1", "Nº de noites de penalização no cancelamento tardio (<48h)", "int"),
        ("no_show_penalizacao", "100", "Penalização (%) da 1ª noite em caso de no-show", "int"),
        ("no_show_hora_limite", "18:00", "Hora limite no dia de entrada antes de marcar no-show", "time"),
        ("estadia_minima_noites", "1", "Número mínimo de noites por reserva", "int"),
        ("estadia_maxima_noites", "30", "Número máximo de noites por reserva", "int"),
        ("antecedencia_maxima_dias", "365", "Antecedência máxima em dias para reservas", "int"),
        ("overbooking_permitido", "false", "Permitir overbooking (true/false)", "bool"),
        ("iva_percentagem", "14", "Taxa de IVA (%) aplicável", "int"),
        ("taxa_servico_percentagem", "0", "Taxa de serviço (%) aplicável", "int"),
        ("idade_crianca_gratis", "5", "Idade máxima (anos) para estadia gratuita de criança", "int"),
        ("idade_crianca_reduzida_ate", "12", "Idade máxima (anos) para tarifa reduzida de criança", "int"),
        ("desconto_crianca_reduzida", "50", "Desconto (%) para criança em tarifa reduzida", "int"),
        ("hospede_extra_taxa", "15000", "Taxa por noite (Kz) para hóspede/cama extra", "int"),
        ("desconto_maximo_recepcionista", "10", "Desconto máximo (%) que um recepcionista pode aplicar sem aprovação", "int"),
    ];

    private readonly ReservasDbContext _db;
    private readonly IMemoryCache _cache;

    public ConfigService(ReservasDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<string> GetStringAsync(string chave, CancellationToken ct = default)
    {
        var cacheKey = $"hotel_cfg_{chave}";
        if (_cache.TryGetValue(cacheKey, out string? cached) && cached is not null)
            return cached;

        var row = await _db.Configuracoes.AsNoTracking().FirstOrDefaultAsync(c => c.Chave == chave, ct);
        var val = row?.Valor ?? Defaults.FirstOrDefault(d => d.Chave == chave).Valor ?? string.Empty;
        _cache.Set(cacheKey, val, TimeSpan.FromSeconds(30));
        return val;
    }

    public async Task<int> GetIntAsync(string chave, CancellationToken ct = default)
        => int.TryParse(await GetStringAsync(chave, ct), out var n) ? n : 0;

    public async Task<bool> GetBoolAsync(string chave, CancellationToken ct = default)
    {
        var s = (await GetStringAsync(chave, ct)).Trim().ToLowerInvariant();
        return s is "true" or "1" or "sim" or "yes";
    }

    public async Task<ConfiguracaoHotel> SetAsync(string chave, string valor, CancellationToken ct = default)
    {
        var row = await _db.Configuracoes.FirstOrDefaultAsync(c => c.Chave == chave, ct);
        if (row is null)
        {
            var def = Defaults.FirstOrDefault(d => d.Chave == chave);
            row = new ConfiguracaoHotel
            {
                Chave = chave,
                Valor = valor,
                Descricao = def.Descricao ?? chave,
                Tipo = def.Tipo ?? "str",
            };
            _db.Configuracoes.Add(row);
        }
        else
        {
            row.Valor = valor;
        }
        await _db.SaveChangesAsync(ct);
        _cache.Remove($"hotel_cfg_{chave}");
        return row;
    }
}
