using System.Net;
using System.Security.Cryptography;
using System.Text;
using HotelGest.Core.Config;
using HotelGest.Reservas.Data;
using HotelGest.Reservas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace HotelGest.Reservas.Services;

public sealed class VoucherService
{
    private const string SvgLogoHotel = """
        <svg width="32" height="32" viewBox="0 0 40 40" fill="none" xmlns="http://www.w3.org/2000/svg">
          <path d="M20 35V14M20 14C20 8 24 5 28 4C25 9 23 12 20 14Z" stroke="#B8955A" stroke-width="1.8" stroke-linecap="round"/>
          <path d="M20 17C14 14 10 9 7 8C11 12 15 15 20 17Z" stroke="#B8955A" stroke-width="1.6" stroke-linecap="round"/>
          <path d="M20 17C26 14 30 9 33 8C29 12 25 15 20 17Z" stroke="#B8955A" stroke-width="1.6" stroke-linecap="round"/>
          <path d="M20 22C14 21 9 18 5 19C10 21 15 22 20 22Z" stroke="#B8955A" stroke-width="1.5" stroke-linecap="round"/>
          <path d="M20 22C26 21 31 18 35 19C30 21 25 22 20 22Z" stroke="#B8955A" stroke-width="1.5" stroke-linecap="round"/>
          <line x1="14" y1="35" x2="26" y2="35" stroke="#B8955A" stroke-width="1.5"/>
        </svg>
        """;

    private readonly ReservasDbContext _db;
    private readonly ConfigService _cfg;
    private readonly PrecoService _preco;
    private readonly IConfiguration _config;

    static VoucherService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public VoucherService(ReservasDbContext db, ConfigService cfg, PrecoService preco, IConfiguration config)
    {
        _db = db;
        _cfg = cfg;
        _preco = preco;
        _config = config;
    }

    public string GerarTokenQr(string codigo)
    {
        var secret = _config["Qr:Secret"] ?? _config["Jwt:Secret"] ?? "palmeiras-suite-hotel-qr-secret";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(codigo.Trim().ToUpperInvariant()));
        return Convert.ToHexString(hash).ToLowerInvariant()[..20];
    }

    public bool VerificarTokenQr(string codigo, string token)
    {
        if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(token))
            return false;
        var esperado = Encoding.UTF8.GetBytes(GerarTokenQr(codigo));
        var recebido = Encoding.UTF8.GetBytes(token.Trim().ToLowerInvariant());
        return esperado.Length == recebido.Length && CryptographicOperations.FixedTimeEquals(esperado, recebido);
    }

    public string ConstruirUrlQr(string codigo) => $"/r/{codigo}?t={GerarTokenQr(codigo)}";

    public static string GerarQrSvg(string conteudo)
    {
        using var gen = new QRCodeGenerator();
        using var data = gen.CreateQrCode(conteudo, QRCodeGenerator.ECCLevel.M);
        var svg = new SvgQRCode(data);
        return svg.GetGraphic(4, "#1F3B2D", "#FCFBF8", false);
    }

    public static byte[] GerarQrPng(string conteudo)
    {
        using var gen = new QRCodeGenerator();
        using var data = gen.CreateQrCode(conteudo, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(data);
        return png.GetGraphic(6);
    }

    public static string FormatarKz(decimal valor)
        => $"{Math.Round(valor, 0):N0}".Replace(",", " ").Replace(".", " ") + " Kz";

    public static string FormatarCodigoBlocos(string codigo)
        => string.Join(" · ", codigo.Split('-'));

    public async Task<string> RenderizarHtmlAsync(Reserva reserva, string lang = "pt", string formato = "a5", CancellationToken ct = default)
    {
        var en = lang == "en";
        var pageSize = formato.Equals("a4", StringComparison.OrdinalIgnoreCase) ? "A4" : "A5";
        var noites = Math.Max(1, reserva.DataSaida.DayNumber - reserva.DataEntrada.DayNumber);
        var horaCi = await _cfg.GetStringAsync("hora_checkin", ct);
        var horaCo = await _cfg.GetStringAsync("hora_checkout", ct);
        var horasGrat = await _cfg.GetIntAsync("cancelamento_gratuito_horas", ct);
        var penNoites = await _cfg.GetIntAsync("cancelamento_tardio_penalizacao", ct);
        var noShowPct = await _cfg.GetIntAsync("no_show_penalizacao", ct);
        var noShowHora = await _cfg.GetStringAsync("no_show_hora_limite", ct);
        var ivaPct = await _cfg.GetIntAsync("iva_percentagem", ct);

        var (primeiraNoite, _) = await _preco.ObterPrecoNoiteAsync(reserva.Quarto.IdTipo, reserva.DataEntrada, ct);
        var penCancel = primeiraNoite * penNoites;
        var penNoShow = Math.Round(primeiraNoite * noShowPct / 100m, 0, MidpointRounding.AwayFromZero);
        var p = horaCi.Split(':');
        var dtCi = reserva.DataEntrada.ToDateTime(new TimeOnly(int.Parse(p[0]), int.Parse(p[1])), DateTimeKind.Utc);
        var limiteGrat = dtCi.AddHours(-horasGrat);

        var totalPago = await _db.Pagamentos
            .Where(x => x.IdReserva == reserva.IdReserva && x.Estado == "confirmado" && (x.Tipo == "sinal" || x.Tipo == "final"))
            .SumAsync(x => (decimal?)x.Valor, ct) ?? 0m;
        var saldo = Math.Max(0, reserva.ValorTotal - totalPago);

        var qrSvg = GerarQrSvg(ConstruirUrlQr(reserva.Codigo));
        static string e(string? s) => WebUtility.HtmlEncode(s) ?? string.Empty;
        var watermark = reserva.Estado == "cancelada"
            ? $"<div class=\"watermark\">{(en ? "CANCELLED" : "CANCELADA")}</div>"
            : string.Empty;
        var avisoPend = reserva.Estado == "pendente"
            ? $"<div class=\"pending-banner\">{(en ? "Awaiting confirmation / deposit payment" : "Aguarda confirmação / pagamento do sinal")} {(reserva.ExpiraEm.HasValue ? reserva.ExpiraEm.Value.ToString("dd/MM HH:mm") : "")}</div>"
            : string.Empty;

        var politica = en
            ? $"Free cancellation until {limiteGrat:dd/MM/yyyy HH:mm}. After that, penalty of {penNoites} night(s) ({FormatarKz(penCancel)}). No-show after {noShowHora}: {FormatarKz(penNoShow)}."
            : $"Cancelamento gratuito até {limiteGrat:dd/MM/yyyy às HH:mm}. Após essa data, penalização de {penNoites} noite(s) ({FormatarKz(penCancel)}). No-show após as {noShowHora}: {FormatarKz(penNoShow)}.";

        return $$"""
        <!doctype html>
        <html lang="{{(en ? "en" : "pt")}}">
        <head>
          <meta charset="utf-8" />
          <title>{{e(reserva.Codigo)}} — Palmeiras Suite Hotel</title>
          <style>
            @page { size: {{pageSize}}; margin: 10mm; }
            * { box-sizing: border-box; }
            body { font-family: 'Segoe UI', Arial, sans-serif; color: #26221D; background: #F7F3EA; margin: 0; padding: 14px; font-size: 11px; line-height: 1.45; }
            .voucher { position: relative; max-width: 680px; margin: 0 auto; background: #FCFBF8; border: 1px solid #B8955A; padding: 18px 20px; overflow: hidden; }
            .watermark { position: absolute; top: 42%; left: 50%; transform: translate(-50%, -50%) rotate(-24deg); font-size: 52px; font-weight: 700; letter-spacing: 8px; color: rgba(153,27,27,0.16); border: 4px solid rgba(153,27,27,0.18); padding: 6px 22px; pointer-events: none; }
            .header { background: #1F3B2D; color: #F7F3EA; padding: 12px 16px; display: flex; justify-content: space-between; align-items: center; margin: -18px -20px 14px -20px; border-bottom: 2px solid #B8955A; }
            .brand { display: flex; align-items: center; gap: 10px; }
            .brand-title { font-family: Georgia, serif; font-size: 15px; letter-spacing: 2.5px; text-transform: uppercase; }
            .brand-sub { font-size: 9px; color: #D1B584; letter-spacing: 1.5px; text-transform: uppercase; }
            .contacts { text-align: right; font-size: 9px; color: #EFE9DC; }
            .top-row { display: flex; justify-content: space-between; align-items: center; gap: 14px; border-bottom: 1px solid #E5DEC9; padding-bottom: 12px; margin-bottom: 12px; }
            .code-label { font-size: 9px; text-transform: uppercase; letter-spacing: 1.5px; color: #94743E; }
            .code-value { font-family: 'Courier New', monospace; font-size: 20px; font-weight: 700; color: #1F3B2D; letter-spacing: 1px; margin: 2px 0; }
            .badge { display: inline-block; padding: 2px 8px; font-size: 9px; text-transform: uppercase; letter-spacing: 1px; border: 1px solid #B8955A; background: #EFE9DC; }
            .pending-banner { background: #FEF3C7; border: 1px solid #D97706; color: #92400E; padding: 6px 10px; margin-bottom: 10px; font-size: 10px; font-weight: 600; }
            .grid { display: grid; grid-template-columns: 1fr 1fr; gap: 10px 18px; margin-bottom: 12px; }
            .sec-title { font-size: 9px; text-transform: uppercase; letter-spacing: 1.5px; color: #94743E; border-bottom: 1px solid #E5DEC9; padding-bottom: 2px; margin-bottom: 5px; }
            .row { display: flex; justify-content: space-between; margin-bottom: 3px; }
            .muted { color: #5A534A; }
            .policy { background: #F7F3EA; border-left: 3px solid #B8955A; padding: 8px 10px; font-size: 10px; margin-bottom: 10px; }
            .footer { border-top: 1px solid #E5DEC9; padding-top: 8px; font-size: 9px; color: #5A534A; display: flex; justify-content: space-between; }
            .qr svg { width: 78px; height: 78px; }
            @media print { body { background: #fff; padding: 0; } }
          </style>
        </head>
        <body>
          <div class="voucher">
            {{watermark}}
            <div class="header">
              <div class="brand">
                {{SvgLogoHotel}}
                <div>
                  <div class="brand-title">Palmeiras Suite Hotel</div>
                  <div class="brand-sub">Talatona · Luanda Sul</div>
                </div>
              </div>
              <div class="contacts">
                <div>{{e(HotelInfo.Telefone)}}</div>
                <div>{{e(HotelInfo.Email)}}</div>
              </div>
            </div>
            {{avisoPend}}
            <div class="top-row">
              <div>
                <div class="code-label">{{(en ? "Reservation Code" : "Código da Reserva")}}</div>
                <div class="code-value">{{e(FormatarCodigoBlocos(reserva.Codigo))}}</div>
                <span class="badge">{{e(reserva.Estado.ToUpperInvariant())}}</span>
                <span class="muted" style="margin-left:8px;font-size:9px;">
                  {{(en ? "Voucher" : "Rótulo")}} v{{reserva.RotuloVersao}} · {{DateTime.UtcNow:dd/MM/yyyy HH:mm}} UTC
                </span>
              </div>
              <div class="qr">{{qrSvg}}</div>
            </div>
            <div class="grid">
              <div>
                <div class="sec-title">{{(en ? "Guest" : "Hóspede Titular")}}</div>
                <div class="row"><span class="muted">{{(en ? "Name" : "Nome")}}</span><strong>{{e(reserva.Cliente.Nome)}}</strong></div>
                <div class="row"><span class="muted">{{(en ? "Document" : "Documento")}}</span><span>{{e(AuditService.MascararDocumento(reserva.Cliente.BiPassaporte))}}</span></div>
                <div class="row"><span class="muted">{{(en ? "Phone" : "Telefone")}}</span><span>{{e(AuditService.MascararTelefone(reserva.Cliente.Telefone))}}</span></div>
              </div>
              <div>
                <div class="sec-title">{{(en ? "Stay & Suite" : "Estadia e Alojamento")}}</div>
                <div class="row"><span class="muted">{{(en ? "Dates" : "Datas")}}</span><strong>{{reserva.DataEntrada:dd/MM/yyyy}} – {{reserva.DataSaida:dd/MM/yyyy}}</strong></div>
                <div class="row"><span class="muted">{{(en ? "Nights / Guests" : "Noites / Hóspedes")}}</span><span>{{noites}} · {{reserva.NHospedes}}</span></div>
                <div class="row"><span class="muted">{{(en ? "Suite / Room" : "Suíte / Quarto")}}</span><strong>{{e(reserva.Quarto.TipoQuarto.Designacao)}} · {{e(reserva.Quarto.Numero)}}</strong></div>
                <div class="row"><span class="muted">{{(en ? "Specs / Beds" : "Área / Camas")}}</span><span>{{reserva.Quarto.TipoQuarto.AreaM2:0.#}} m² · {{reserva.Quarto.TipoQuarto.NCasasBanho}} WC · {{e(TipoQuartoHelper.FormatarCamasResumo(reserva.Quarto.TipoQuarto, en))}}</span></div>
              </div>
            </div>
            <div class="grid">
              <div>
                <div class="sec-title">{{(en ? "Check-in Rules" : "Horários e Documentos")}}</div>
                <div>Check-in: {{e(horaCi)}} · Check-out: {{e(horaCo)}}</div>
                <div class="muted">{{(en ? "Valid ID/Passport required at check-in. Minimum age: 18." : "BI ou Passaporte obrigatório no check-in. Idade mínima: 18 anos.")}}</div>
              </div>
              <div>
                <div class="sec-title">{{(en ? "Financial Summary" : "Resumo de Valores")}}</div>
                <div class="row"><span class="muted">{{(en ? "Total (VAT incl.)" : "Total (IVA incl.)")}} ({{ivaPct}}%)</span><strong>{{e(FormatarKz(reserva.ValorTotal))}}</strong></div>
                <div class="row"><span class="muted">{{(en ? "Deposit Paid" : "Sinal Pago")}}</span><span>{{e(FormatarKz(totalPago))}}</span></div>
                <div class="row"><span class="muted">{{(en ? "Balance Due" : "Saldo a Pagar")}}</span><strong style="color:#1F3B2D;">{{e(FormatarKz(saldo))}}</strong></div>
              </div>
            </div>
            <div class="policy">
              <strong>{{(en ? "Cancellation & No-Show Policy" : "Política de Cancelamento e No-Show")}}:</strong> {{e(politica)}}
            </div>
            <div class="footer">
              <span>{{(en ? "Present this voucher at reception." : "Apresente este rótulo (impresso ou no telemóvel) na recepção.")}}</span>
              <span>{{(en ? "Not a tax invoice." : "Este documento não é uma factura.")}}</span>
            </div>
          </div>
        </body>
        </html>
        """;
    }

    public async Task<byte[]> RenderizarPdfAsync(Reserva reserva, string lang = "pt", string formato = "a5", CancellationToken ct = default)
    {
        var en = lang == "en";
        var pageSize = formato.Equals("a4", StringComparison.OrdinalIgnoreCase) ? PageSizes.A4 : PageSizes.A5;
        var noites = Math.Max(1, reserva.DataSaida.DayNumber - reserva.DataEntrada.DayNumber);
        var horaCi = await _cfg.GetStringAsync("hora_checkin", ct);
        var horaCo = await _cfg.GetStringAsync("hora_checkout", ct);
        var horasGrat = await _cfg.GetIntAsync("cancelamento_gratuito_horas", ct);
        var penNoites = await _cfg.GetIntAsync("cancelamento_tardio_penalizacao", ct);
        var (primeiraNoite, _) = await _preco.ObterPrecoNoiteAsync(reserva.Quarto.IdTipo, reserva.DataEntrada, ct);
        var totalPago = await _db.Pagamentos
            .Where(x => x.IdReserva == reserva.IdReserva && x.Estado == "confirmado" && (x.Tipo == "sinal" || x.Tipo == "final"))
            .SumAsync(x => (decimal?)x.Valor, ct) ?? 0m;
        var saldo = Math.Max(0, reserva.ValorTotal - totalPago);

        var qrPng = GerarQrPng(ConstruirUrlQr(reserva.Codigo));

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(pageSize);
                page.Margin(12, Unit.Millimetre);
                page.PageColor("#F7F3EA");
                page.DefaultTextStyle(x => x.FontSize(9).FontColor("#26221D"));

                page.Header().Background("#1F3B2D").Padding(10).Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("PALMEIRAS SUITE HOTEL").FontSize(13).Bold().FontColor("#F7F3EA");
                        col.Item().Text("TALATONA · LUANDA SUL").FontSize(7).FontColor("#D1B584");
                    });
                    row.ConstantItem(130).AlignRight().Column(col =>
                    {
                        col.Item().Text(HotelInfo.Telefone).FontSize(7.5f).FontColor("#F7F3EA");
                        col.Item().Text(HotelInfo.Email).FontSize(7.5f).FontColor("#EFE9DC");
                    });
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Spacing(8);

                    if (reserva.Estado == "cancelada")
                    {
                        col.Item().Background("#FEE2E2").Border(1).BorderColor("#DC2626").Padding(5)
                            .Text(en ? "CANCELLED RESERVATION" : "RESERVA CANCELADA")
                            .Bold().FontColor("#991B1B").AlignCenter();
                    }

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text(en ? "RESERVATION CODE" : "CÓDIGO DA RESERVA").FontSize(7).FontColor("#94743E");
                            c.Item().Text(FormatarCodigoBlocos(reserva.Codigo)).FontSize(15).Bold().FontColor("#1F3B2D");
                            c.Item().Text($"{reserva.Estado.ToUpperInvariant()} · {(en ? "Voucher" : "Rótulo")} v{reserva.RotuloVersao}").FontSize(8);
                        });
                        row.ConstantItem(65).Image(qrPng);
                    });

                    col.Item().LineHorizontal(0.5f).LineColor("#D8CFC0");

                    void Linha(string k, string v) => col.Item().Row(r =>
                    {
                        r.RelativeItem().Text(k).FontColor("#5A534A");
                        r.RelativeItem().AlignRight().Text(v).Bold();
                    });

                    Linha(en ? "Guest" : "Hóspede", $"{reserva.Cliente.Nome} ({AuditService.MascararDocumento(reserva.Cliente.BiPassaporte)})");
                    Linha(en ? "Dates" : "Datas", $"{reserva.DataEntrada:dd/MM/yyyy} – {reserva.DataSaida:dd/MM/yyyy} ({noites} {(en ? "nights" : "noites")})");
                    Linha(en ? "Times" : "Horários", $"Check-in {horaCi} · Check-out {horaCo}");
                    Linha(en ? "Suite" : "Suíte", $"{reserva.Quarto.TipoQuarto.Designacao} · {reserva.Quarto.Numero}");
                    Linha(en ? "Specs & Beds" : "Área e Camas", $"{reserva.Quarto.TipoQuarto.AreaM2:0.#} m² · {reserva.Quarto.TipoQuarto.NCasasBanho} WC · {TipoQuartoHelper.FormatarCamasResumo(reserva.Quarto.TipoQuarto, en)}");
                    Linha("Total", FormatarKz(reserva.ValorTotal));
                    Linha(en ? "Deposit Paid" : "Sinal Pago", FormatarKz(totalPago));
                    Linha(en ? "Balance Due" : "Saldo a Pagar", FormatarKz(saldo));

                    col.Item().Background("#EFE9DC").Padding(6).Text(
                        en
                            ? $"Cancellation policy: free until {horasGrat}h before check-in; after that {penNoites} night(s) ({FormatarKz(primeiraNoite * penNoites)})."
                            : $"Política de cancelamento: gratuito até {horasGrat}h antes da entrada; após esse prazo, {penNoites} noite(s) ({FormatarKz(primeiraNoite * penNoites)})."
                    ).FontSize(7.5f);
                });

                page.Footer().Column(f =>
                {
                    f.Item().LineHorizontal(0.5f).LineColor("#D8CFC0");
                    f.Item().PaddingTop(4).Row(row =>
                    {
                        row.RelativeItem().Text(en ? "Present this voucher at reception." : "Apresente este rótulo na recepção.").FontSize(7.5f).FontColor("#5A534A");
                        row.RelativeItem().AlignRight().Text(en ? "Not a tax invoice." : "Este documento não é uma factura.").FontSize(7.5f).FontColor("#5A534A");
                    });
                });
            });
        });

        return doc.GeneratePdf();
    }
}
