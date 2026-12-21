using HotelGest.Reservas.Data;
using HotelGest.Reservas.Services;
using Microsoft.EntityFrameworkCore;

namespace HotelGest.Api.HostedServices;

public sealed class OutboxBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxBackgroundService> _logger;

    public OutboxBackgroundService(IServiceScopeFactory scopeFactory, ILogger<OutboxBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ReservasDbContext>();
                var pendentes = await db.EventosIntegracao
                    .Where(e => !e.Processado)
                    .OrderBy(e => e.IdEvento)
                    .Take(50)
                    .ToListAsync(stoppingToken);

                if (pendentes.Count > 0)
                {
                    foreach (var ev in pendentes)
                        ev.Processado = true;
                    await db.SaveChangesAsync(stoppingToken);
                    _logger.LogDebug("Outbox: {Count} eventos marcados como processados.", pendentes.Count);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erro ao processar outbox de eventos.");
            }
        }
    }
}

public sealed class NightAuditHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NightAuditHostedService> _logger;
    private DateOnly? _ultimoDiaExecutado;

    public NightAuditHostedService(IServiceScopeFactory scopeFactory, ILogger<NightAuditHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
                var luandaNow = DateTime.UtcNow.AddHours(1);
                var hoje = DateOnly.FromDateTime(luandaNow);
                if (luandaNow.Hour == 0 && _ultimoDiaExecutado != hoje)
                {
                    using var scope = _scopeFactory.CreateScope();
                    var audit = scope.ServiceProvider.GetRequiredService<NightAuditService>();
                    await audit.ExecutarFechoDiaAsync(dataRef: hoje.AddDays(-1), ct: stoppingToken);
                    _ultimoDiaExecutado = hoje;
                    _logger.LogInformation("Auditoria nocturna automática concluída para {Dia}.", hoje.AddDays(-1));
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erro na auditoria nocturna automática.");
            }
        }
    }
}
