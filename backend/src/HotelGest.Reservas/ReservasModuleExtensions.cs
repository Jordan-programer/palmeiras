using FluentValidation;
using HotelGest.Core.Contracts;
using HotelGest.Core.Data;
using HotelGest.Core.Events;
using HotelGest.Reservas.Adapters;
using HotelGest.Reservas.Data;
using HotelGest.Reservas.Dtos;
using HotelGest.Reservas.Services;
using HotelGest.Reservas.Validators;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HotelGest.Reservas;

public static class ReservasModuleExtensions
{
    public static IServiceCollection AddReservasModule(this IServiceCollection services, IConfiguration config)
    {
        var connStr = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default não configurada.");
        services.AddDbContext<ReservasDbContext>(opt =>
            opt.UseSqlServer(connStr, sql =>
            {
                sql.MigrationsHistoryTable("__EFMigrationsHistory_Reservas", DbSchemas.Reservas);
                sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
            }));

        services.AddMemoryCache();
        services.AddSingleton<IEventBus, InMemoryEventBus>();
        services.AddScoped<ConfigService>();
        services.AddScoped<AuditService>();
        services.AddScoped<PrecoService>();
        services.AddScoped<DisponibilidadeService>();
        services.AddScoped<ReservasService>();
        services.AddScoped<IReservasIntegracao>(sp => sp.GetRequiredService<ReservasService>());
        services.AddScoped<IJoolService, JoolService>();
        services.AddScoped<VoucherService>();
        services.AddScoped<NightAuditService>();
        services.AddSingleton<INotificationService, SimulatedNotificationService>();

        services.AddScoped<IValidator<ClienteCreateDto>, ClienteCreateValidator>();
        services.AddScoped<IValidator<ReservaCreateDto>, ReservaCreateValidator>();

        var integracaoM2 = string.Equals(config["Integracao:M2"], "true", StringComparison.OrdinalIgnoreCase);
        if (integracaoM2)
            services.AddHttpClient<IConsumosAdapter, ConsumosM2HttpAdapter>();
        else
            services.AddScoped<IConsumosAdapter, ConsumosStubAdapter>();

        return services;
    }
}
