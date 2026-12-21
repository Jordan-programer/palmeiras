using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;

namespace HotelGest.Core.Events;

[Table("evento_integracao")]
public sealed class EventoIntegracao
{
    [Key]
    [Column("id_evento")]
    public int IdEvento { get; set; }

    [Column("tipo")]
    [MaxLength(80)]
    public string Tipo { get; set; } = string.Empty;

    [Column("payload_json")]
    public string PayloadJson { get; set; } = "{}";

    [Column("criado_em")]
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    [Column("processado")]
    public bool Processado { get; set; }
}

public sealed record ReservaConfirmadaEvent(int IdReserva, string Codigo, int IdQuarto, int IdCliente);
public sealed record ReservaCanceladaEvent(int IdReserva, string Codigo, int IdQuarto, int IdCliente, decimal SinalRetido);
public sealed record HospedagemCheckinEvent(int IdHospedagem, int IdQuarto, int IdCliente, int? IdReserva);
public sealed record HospedagemCheckoutEvent(int IdHospedagem, int IdQuarto, int IdCliente, decimal TotalAlojamento, decimal TotalConsumos);

public interface IEventBus
{
    void Subscribe(string eventType, Func<string, CancellationToken, Task> handler);
    Task PublishLocalAsync(string eventType, object payload, CancellationToken ct = default);
}

public sealed class InMemoryEventBus : IEventBus
{
    private readonly ConcurrentDictionary<string, List<Func<string, CancellationToken, Task>>> _handlers = new();

    public void Subscribe(string eventType, Func<string, CancellationToken, Task> handler)
    {
        var list = _handlers.GetOrAdd(eventType, _ => new List<Func<string, CancellationToken, Task>>());
        lock (list)
        {
            list.Add(handler);
        }
    }

    public async Task PublishLocalAsync(string eventType, object payload, CancellationToken ct = default)
    {
        var json = payload as string ?? JsonSerializer.Serialize(payload);
        if (!_handlers.TryGetValue(eventType, out var list))
            return;

        List<Func<string, CancellationToken, Task>> snapshot;
        lock (list)
        {
            snapshot = list.ToList();
        }
        foreach (var handler in snapshot)
        {
            await handler(json, ct);
        }
    }
}
