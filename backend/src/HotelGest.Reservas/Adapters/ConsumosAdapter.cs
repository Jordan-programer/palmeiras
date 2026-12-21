using System.Net.Http.Json;
using HotelGest.Core.Contracts;
using Microsoft.Extensions.Configuration;

namespace HotelGest.Reservas.Adapters;

public sealed class ConsumosStubAdapter : IConsumosAdapter
{
    public Task<IReadOnlyList<ConsumoItemDto>> ObterConsumosAsync(int idHospedagem, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<ConsumoItemDto>>(Array.Empty<ConsumoItemDto>());
}

public sealed class ConsumosM2HttpAdapter : IConsumosAdapter
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public ConsumosM2HttpAdapter(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    public async Task<IReadOnlyList<ConsumoItemDto>> ObterConsumosAsync(int idHospedagem, CancellationToken ct = default)
    {
        var baseUrl = (_config["Integracao:M2BaseUrl"] ?? "http://localhost:8000/api/restaurante").TrimEnd('/');
        try
        {
            var items = await _http.GetFromJsonAsync<List<ConsumoItemDto>>(
                $"{baseUrl}/integracao/hospedagens/{idHospedagem}/consumos", ct);
            return items ?? [];
        }
        catch
        {
            return Array.Empty<ConsumoItemDto>();
        }
    }
}
