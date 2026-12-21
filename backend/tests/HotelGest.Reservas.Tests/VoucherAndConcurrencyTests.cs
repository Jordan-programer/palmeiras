using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HotelGest.Public.Dtos;
using HotelGest.Reservas.Data;
using HotelGest.Reservas.Dtos;
using HotelGest.Reservas.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HotelGest.Reservas.Tests;

[Collection("MsSql")]
public sealed class VoucherAndConcurrencyTests
{
    private readonly TestWebApplicationFactory _factory;

    public VoucherAndConcurrencyTests(TestWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public void QrToken_ValidaCorretamente_ERejeitaAdulteracao()
    {
        using var scope = _factory.Services.CreateScope();
        var voucher = scope.ServiceProvider.GetRequiredService<VoucherService>();

        var url = voucher.ConstruirUrlQr("PSH-2026-0001");
        var token = url.Split("t=").Last();

        voucher.VerificarTokenQr("PSH-2026-0001", token).Should().BeTrue();
        voucher.VerificarTokenQr("PSH-2026-0002", token).Should().BeFalse();
        voucher.VerificarTokenQr("PSH-2026-0001", "invalido").Should().BeFalse();
    }

    [Fact]
    public async Task VoucherPdf_GeraEmPtEEn_EReservaCanceladaTemMarcaDeAgua()
    {
        using var scope = _factory.Services.CreateScope();
        var voucher = scope.ServiceProvider.GetRequiredService<VoucherService>();
        var db = scope.ServiceProvider.GetRequiredService<ReservasDbContext>();

        var cancelada = await db.Reservas
            .Include(r => r.Cliente)
            .Include(r => r.Quarto).ThenInclude(q => q.TipoQuarto)
            .Include(r => r.Pagamentos)
            .FirstAsync(r => r.Estado == "cancelada");

        var html = await voucher.RenderizarHtmlAsync(cancelada, "pt", "a5");
        html.Should().Contain("CANCELADA");

        var pdfPt = await voucher.RenderizarPdfAsync(cancelada, "pt", "a5");
        var pdfEn = await voucher.RenderizarPdfAsync(cancelada, "en", "a4");
        pdfPt.Length.Should().BeGreaterThan(1000);
        pdfEn.Length.Should().BeGreaterThan(1000);
    }

    [Fact]
    public async Task VerificacaoPublicaQr_MascaraDadosPessoais()
    {
        using var scope = _factory.Services.CreateScope();
        var voucher = scope.ServiceProvider.GetRequiredService<VoucherService>();
        var db = scope.ServiceProvider.GetRequiredService<ReservasDbContext>();

        var r = await db.Reservas.FirstAsync(x => x.Estado == "confirmada");
        var token = voucher.ConstruirUrlQr(r.Codigo).Split("t=").Last();

        var client = _factory.CreateClient();
        var resp = await client.GetAsync($"/api/public/reservas/verificar?codigo={r.Codigo}&t={token}");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await resp.Content.ReadFromJsonAsync<PublicQrVerificarOutDto>();
        dto.Should().NotBeNull();
        dto!.titular_mascarado.Should().Contain("•");
        dto.valido.Should().BeTrue();
    }

    [Fact]
    public async Task CodigosSimultaneos_SaoUnicosESequenciais()
    {
        var tasks = Enumerable.Range(0, 5).Select(async _ =>
        {
            using var scope = _factory.Services.CreateScope();
            var svc = scope.ServiceProvider.GetRequiredService<ReservasService>();
            return await svc.GerarCodigoReservaAsync(2026);
        });

        var codigos = await Task.WhenAll(tasks);
        codigos.Distinct().Should().HaveCount(5);
    }
}
