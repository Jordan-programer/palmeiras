using HotelGest.Api.Data;
using HotelGest.Auth.Data;
using HotelGest.Core.Data;
using HotelGest.Reservas.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;
using Xunit;

namespace HotelGest.Reservas.Tests;

[CollectionDefinition("MsSql")]
public sealed class MsSqlCollection : ICollectionFixture<TestWebApplicationFactory> { }

public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private MsSqlContainer? _container;
    private string _connectionString = string.Empty;

    public string ConnectionString => _connectionString;

    public async Task InitializeAsync()
    {
        var fallback = Environment.GetEnvironmentVariable("HOTELGEST_TEST_CONNECTION_STRING");
        if (!string.IsNullOrWhiteSpace(fallback))
        {
            _connectionString = fallback;
        }
        else
        {
            _container = new MsSqlBuilder()
                .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
                .Build();
            await _container.StartAsync();

            var csb = new SqlConnectionStringBuilder(_container.GetConnectionString())
            {
                InitialCatalog = "HotelGestTests",
                TrustServerCertificate = true
            };

            await using var masterConn = new SqlConnection(_container.GetConnectionString());
            await masterConn.OpenAsync();
            await using var cmd = masterConn.CreateCommand();
            cmd.CommandText = "IF DB_ID('HotelGestTests') IS NULL CREATE DATABASE [HotelGestTests];";
            await cmd.ExecuteNonQueryAsync();

            _connectionString = csb.ConnectionString;
        }

        using var scope = Services.CreateScope();
        var authDb = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var resDb = scope.ServiceProvider.GetRequiredService<ReservasDbContext>();
        await authDb.Database.MigrateAsync();
        await resDb.Database.MigrateAsync();
        await DbSeeder.SeedAsync(scope.ServiceProvider);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            var descriptors = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<AuthDbContext>)
                         || d.ServiceType == typeof(DbContextOptions<ReservasDbContext>))
                .ToList();
            foreach (var d in descriptors)
                services.Remove(d);

            services.AddDbContext<AuthDbContext>(o =>
                o.UseSqlServer(_connectionString, sql =>
                {
                    sql.MigrationsHistoryTable("__EFMigrationsHistory_Auth", DbSchemas.Auth);
                    sql.EnableRetryOnFailure(3);
                }));

            services.AddDbContext<ReservasDbContext>(o =>
                o.UseSqlServer(_connectionString, sql =>
                {
                    sql.MigrationsHistoryTable("__EFMigrationsHistory_Reservas", DbSchemas.Reservas);
                    sql.EnableRetryOnFailure(3);
                }));
        });
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        if (_container is not null)
            await _container.DisposeAsync();
    }
}
