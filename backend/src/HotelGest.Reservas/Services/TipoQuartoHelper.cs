using System.Text.Json;
using HotelGest.Core.Exceptions;
using HotelGest.Reservas.Entities;

namespace HotelGest.Reservas.Services;

public sealed record CamaSpec(string tipo, int qtd);
public sealed record QuartoDormirSpec(int quarto, List<CamaSpec> camas);

public static class TipoQuartoHelper
{
    private static readonly HashSet<string> TiposCamaValidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "twin", "queen", "king", "sofa_cama"
    };

    public static List<QuartoDormirSpec> ParseCamas(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<QuartoDormirSpec>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public static void ValidarCamasJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new DomainException(400, "camas_json obrigatório.");

        List<QuartoDormirSpec>? lista;
        try
        {
            lista = JsonSerializer.Deserialize<List<QuartoDormirSpec>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch
        {
            throw new DomainException(400, "camas_json inválido.");
        }

        if (lista is null || lista.Count == 0)
            throw new DomainException(400, "Indique pelo menos um quarto de dormir em camas_json.");

        foreach (var q in lista)
        {
            if (q.quarto < 1 || q.camas is null || q.camas.Count == 0)
                throw new DomainException(400, "Cada quarto de dormir deve conter pelo menos uma cama.");
            foreach (var c in q.camas)
            {
                if (!TiposCamaValidos.Contains(c.tipo) || c.qtd < 1)
                    throw new DomainException(400, $"Tipo de cama inválido '{c.tipo}'. Aceites: twin, queen, king, sofa_cama.");
            }
        }
    }

    public static string FormatarCamasResumo(TipoQuarto tipo, bool en = false)
    {
        var specs = ParseCamas(tipo.CamasJson);
        if (specs.Count == 0)
            return en ? $"{tipo.NQuartosDormir} bedroom(s)" : $"{tipo.NQuartosDormir} quarto(s) de dormir";

        var partes = specs.Select(q =>
        {
            var camasTxt = string.Join(", ", q.camas.Select(c =>
            {
                var nomeCama = c.tipo.ToLowerInvariant() switch
                {
                    "twin" => en ? (c.qtd > 1 ? "twin beds" : "twin bed") : (c.qtd > 1 ? "camas twin" : "cama twin"),
                    "queen" => en ? (c.qtd > 1 ? "queen beds" : "queen bed") : (c.qtd > 1 ? "camas queen" : "cama queen"),
                    "king" => en ? (c.qtd > 1 ? "king beds" : "king bed") : (c.qtd > 1 ? "camas king" : "cama king"),
                    "sofa_cama" => en ? (c.qtd > 1 ? "sofa beds" : "sofa bed") : (c.qtd > 1 ? "sofás-cama" : "sofá-cama"),
                    _ => c.tipo
                };
                return $"{c.qtd} {nomeCama}";
            }));
            return en ? $"Bedroom {q.quarto}: {camasTxt}" : $"Quarto {q.quarto}: {camasTxt}";
        });

        var resumo = string.Join(" | ", partes);
        if (tipo.CamasSofa > 0)
        {
            var sofaTxt = en
                ? $"{tipo.CamasSofa} sofa bed(s) in living room"
                : $"{tipo.CamasSofa} sofá(s)-cama na sala";
            resumo = $"{resumo} + {sofaTxt}";
        }
        return resumo;
    }

    public static string[] ParseGaleria(TipoQuarto tipo)
    {
        if (!string.IsNullOrWhiteSpace(tipo.GaleriaJson))
        {
            try
            {
                var arr = JsonSerializer.Deserialize<string[]>(tipo.GaleriaJson);
                if (arr is { Length: > 0 })
                    return arr;
            }
            catch { }
        }
        return string.IsNullOrWhiteSpace(tipo.Imagem) ? [] : [tipo.Imagem];
    }
}
