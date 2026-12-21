using System.Threading.RateLimiting;
using HotelGest.Api.Data;
using HotelGest.Api.HostedServices;
using HotelGest.Api.Middleware;
using HotelGest.Auth;
using HotelGest.Auth.Data;
using HotelGest.Housekeeping;
using HotelGest.Public;
using HotelGest.Reservas;
using HotelGest.Reservas.Data;
using HotelGest.Reservas.Services;
using HotelGest.Restaurante;
using HotelGest.RhFinanceiro;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.PropertyNamingPolicy = null;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "HotelGest API — Palmeiras Suite Hotel",
        Version = "v1",
        Description = "API do Sistema HotelGest (M1 Reservas e Recepção, Autenticação Comum e Site Público)."
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Token JWT no formato: Bearer {token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var allowedOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
    ?? ["http://localhost:5173", "http://127.0.0.1:5173"];

builder.Services.AddCors(opts =>
{
    opts.AddPolicy("HotelGestCors", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

builder.Services.AddRateLimiter(opts =>
{
    opts.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    opts.AddFixedWindowLimiter("public-booking", o =>
    {
        o.PermitLimit = 10;
        o.Window = TimeSpan.FromMinutes(1);
        o.QueueLimit = 0;
    });
    opts.AddFixedWindowLimiter("public-lookup", o =>
    {
        o.PermitLimit = 30;
        o.Window = TimeSpan.FromMinutes(1);
        o.QueueLimit = 0;
    });
});

// Módulos
builder.Services.AddAuthModule(builder.Configuration);
builder.Services.AddReservasModule(builder.Configuration);
builder.Services.AddPublicModule();
builder.Services.AddRestauranteModule();
builder.Services.AddHousekeepingModule();
builder.Services.AddRhFinanceiroModule();

// Serviços em segundo plano
builder.Services.AddHostedService<OutboxBackgroundService>();
builder.Services.AddHostedService<NightAuditHostedService>();

var app = builder.Build();

// Healthcheck de arranque à base de dados SQL Server (Secção 0.8.1)
if (!app.Environment.IsEnvironment("Testing"))
{
    var connStr = builder.Configuration.GetConnectionString("Default") ?? "";
    var csb = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connStr);
    try
    {
        await using var conn = new Microsoft.Data.SqlClient.SqlConnection(connStr);
        await conn.OpenAsync();
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"[ERRO CRÍTICO] Não foi possível ligar ao SQL Server (Servidor: '{csb.DataSource}', Base: '{csb.InitialCatalog}', Utilizador: '{csb.UserID}').");
        Console.Error.WriteLine($"Detalhe: {ex.Message}");
        Environment.ExitCode = 1;
        return;
    }
}

// Comandos CLI: dotnet run -- seed | dotnet run -- fecho-dia
if (args.Contains("seed"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AuthDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<ReservasDbContext>().Database.MigrateAsync();
    await DbSeeder.SeedAsync(scope.ServiceProvider);
    Console.WriteLine("Seed concluído com sucesso.");
    return;
}

if (args.Contains("fecho-dia"))
{
    using var scope = app.Services.CreateScope();
    var audit = scope.ServiceProvider.GetRequiredService<NightAuditService>();
    var luandaHoje = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(1));
    var resumo = await audit.ExecutarFechoDiaAsync(dataRef: luandaHoje);
    Console.WriteLine($"Fecho do dia {luandaHoje} concluído: Ocupação {resumo.taxa_ocupacao_pct}%, ADR {resumo.adr} Kz.");
    return;
}

// Migração automática + seed em Development (ou se BD ainda vazia)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AuthDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<ReservasDbContext>().Database.MigrateAsync();
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "HotelGest API v1");
    c.RoutePrefix = "api/docs";
});

app.UseCors("HotelGestCors");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "ok",
    service = "HotelGest.Api",
    stack = ".NET 8 / C# 12"
}));

app.MapControllers();

app.Run();

public partial class Program { }
