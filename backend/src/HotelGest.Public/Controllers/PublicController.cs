using System.Data;
using System.Text.Json;
using System.Text.RegularExpressions;
using HotelGest.Core.Config;
using HotelGest.Core.Contracts;
using HotelGest.Core.Exceptions;
using HotelGest.Public.Dtos;
using HotelGest.Reservas.Data;
using HotelGest.Reservas.Dtos;
using HotelGest.Reservas.Entities;
using HotelGest.Reservas.Services;
using HotelGest.Reservas.Validators;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace HotelGest.Public.Controllers;

[ApiController]
[Route("api/public")]
[Tags("Site Público")]
public sealed partial class PublicController : ControllerBase
{
    private readonly ReservasDbContext _db;
    private readonly DisponibilidadeService _disponibilidade;
    private readonly PrecoService _preco;
    private readonly ReservasService _reservas;
    private readonly VoucherService _voucher;
    private readonly ConfigService _config;
    private readonly AuditService _audit;
    private readonly IJoolService _jool;
    private readonly INotificationService _notif;

    public PublicController(
        ReservasDbContext db,
        DisponibilidadeService disponibilidade,
        PrecoService preco,
        ReservasService reservas,
        VoucherService voucher,
        ConfigService config,
        AuditService audit,
        IJoolService jool,
        INotificationService notif)
    {
        _db = db;
        _disponibilidade = disponibilidade;
        _preco = preco;
        _reservas = reservas;
        _voucher = voucher;
        _config = config;
        _audit = audit;
        _jool = jool;
        _notif = notif;
    }

    [HttpGet("hotel-info")]
    public IActionResult GetHotelInfo() => Ok(HotelInfo.ToApiResponse());

    [HttpGet("quartos")]
    [HttpGet("tipos-quarto")]
    public async Task<IActionResult> ListarTiposQuarto(
        [FromQuery] int? hospedes,
        [FromQuery] int? quartos_dormir,
        [FromQuery] string? comodidades,
        CancellationToken ct = default)
    {
        var query = _db.TiposQuarto
            .Include(t => t.Tarifas)
            .Include(t => t.Fotos)
            .Include(t => t.TipoQuartoComodidades).ThenInclude(tc => tc.Comodidade)
            .Where(t => t.Activo);

        if (hospedes.HasValue && hospedes.Value > 0)
            query = query.Where(t => t.MaxHospedes >= hospedes.Value);
        if (quartos_dormir.HasValue && quartos_dormir.Value > 0)
            query = query.Where(t => t.NQuartosDormir == quartos_dormir.Value);

        var tipos = await query.OrderBy(t => t.IdTipo).ToListAsync(ct);

        var filtroCodigos = string.IsNullOrWhiteSpace(comodidades)
            ? []
            : comodidades.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(c => c.ToLowerInvariant())
                .ToHashSet();

        if (filtroCodigos.Count > 0)
        {
            tipos = tipos.Where(t =>
            {
                var cods = t.TipoQuartoComodidades.Select(tc => tc.Comodidade.Codigo.ToLowerInvariant()).ToHashSet();
                return filtroCodigos.All(f => cods.Contains(f));
            }).ToList();
        }

        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        var result = new List<object>(tipos.Count);

        foreach (var t in tipos)
            result.Add(await MapPublicTipoQuartoAsync(t, hoje, ct));

        return Ok(result);
    }

    [HttpGet("tipos-quarto/{id_tipo:int}")]
    public async Task<IActionResult> ObterTipoQuartoPublico(int id_tipo, CancellationToken ct)
    {
        var t = await _db.TiposQuarto
            .Include(x => x.Tarifas)
            .Include(x => x.Fotos)
            .Include(x => x.TipoQuartoComodidades).ThenInclude(tc => tc.Comodidade)
            .FirstOrDefaultAsync(x => x.IdTipo == id_tipo && x.Activo, ct);
        if (t is null)
            throw new DomainException(404, "Tipo de suíte não encontrado.");

        return Ok(await MapPublicTipoQuartoAsync(t, DateOnly.FromDateTime(DateTime.UtcNow), ct));
    }

    private async Task<object> MapPublicTipoQuartoAsync(TipoQuarto t, DateOnly hoje, CancellationToken ct)
    {
        var (tarifaActual, _) = await _preco.ObterPrecoNoiteAsync(t.IdTipo, hoje, ct);
        var baixa = t.Tarifas.Where(x => x.Epoca == "baixa").Select(x => x.PrecoNoite).DefaultIfEmpty(tarifaActual).Min();
        var alta = t.Tarifas.Where(x => x.Epoca == "alta").Select(x => x.PrecoNoite).DefaultIfEmpty(tarifaActual).Max();

        var comsPt = t.TipoQuartoComodidades.Count > 0
            ? t.TipoQuartoComodidades.Select(tc => tc.Comodidade.NomePt).ToArray()
            : t.Comodidades.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var fotosUnicas = t.Fotos
            .GroupBy(f => f.HashConteudo)
            .Select(g => g.First())
            .OrderByDescending(f => f.Principal)
            .ThenBy(f => f.Ordem)
            .ThenBy(f => f.IdFoto)
            .Select(f => new
            {
                id_foto = f.IdFoto,
                id_tipo = f.IdTipo,
                caminho = f.Caminho,
                legenda_pt = f.LegendaPt,
                legenda_en = f.LegendaEn,
                categoria = f.Categoria,
                ordem = f.Ordem,
                principal = f.Principal,
                hash_conteudo = f.HashConteudo
            })
            .ToArray();

        var galeria = fotosUnicas.Length > 0
            ? fotosUnicas.Select(f => f.caminho).ToArray()
            : TipoQuartoHelper.ParseGaleria(t).Distinct().ToArray();

        return new
        {
            id_tipo = t.IdTipo,
            designacao = t.Designacao,
            descricao = t.Descricao,
            capacidade = t.Capacidade,
            max_hospedes = t.MaxHospedes,
            camas_sofa = t.CamasSofa,
            area_m2 = t.AreaM2,
            n_quartos_dormir = t.NQuartosDormir,
            n_casas_banho = t.NCasasBanho,
            camas_resumo = TipoQuartoHelper.FormatarCamasResumo(t, false),
            camas_resumo_en = TipoQuartoHelper.FormatarCamasResumo(t, true),
            vista = t.Vista,
            entrada_privativa = t.EntradaPrivativa,
            varanda = t.Varanda,
            jacuzzi = t.Jacuzzi,
            acesso_lounge_executivo = t.AcessoLoungeExecutivo,
            sala_estar = t.SalaEstar,
            sala_jantar = t.SalaJantar,
            kitchenette = t.Kitchenette,
            comodidades = comsPt,
            comodidades_codigos = t.TipoQuartoComodidades.Select(tc => tc.Comodidade.Codigo).ToArray(),
            imagem = galeria.FirstOrDefault() ?? t.Imagem,
            galeria,
            fotos = fotosUnicas,
            preco_atual = tarifaActual,
            preco_baixa = baixa,
            preco_alta = alta
        };
    }

    [HttpGet("comodidades")]
    public async Task<IActionResult> ListarComodidadesPublicas(CancellationToken ct)
    {
        var list = await _db.Comodidades.AsNoTracking().OrderBy(c => c.IdComodidade).ToListAsync(ct);
        return Ok(list.Select(c => new
        {
            id_comodidade = c.IdComodidade,
            codigo = c.Codigo,
            nome_pt = c.NomePt,
            nome_en = c.NomeEn,
            categoria = c.Categoria
        }));
    }

    [HttpGet("disponibilidade")]
    public async Task<IActionResult> ConsultarDisponibilidade(
        [FromQuery] DateOnly data_entrada,
        [FromQuery] DateOnly data_saida,
        [FromQuery] int n_hospedes = 1,
        CancellationToken ct = default)
    {
        if (data_saida <= data_entrada)
            throw new DomainException(400, "A data de saída deve ser posterior à data de entrada.");

        var minNoites = await _config.GetIntAsync("estadia_minima_noites", ct);
        var maxNoites = await _config.GetIntAsync("estadia_maxima_noites", ct);
        var noites = data_saida.DayNumber - data_entrada.DayNumber;
        if (noites < minNoites || noites > maxNoites)
            throw new DomainException(400, $"A estadia deve ter entre {minNoites} e {maxNoites} noites.");

        var livres = await _disponibilidade.ListarQuartosDisponiveisAsync(data_entrada, data_saida, n_hospedes, null, ct);
        var porTipo = livres.GroupBy(q => q.IdTipo).ToDictionary(g => g.Key, g => g.Count());

        var tipos = await _db.TiposQuarto
            .Include(t => t.TipoQuartoComodidades).ThenInclude(tc => tc.Comodidade)
            .Where(t => t.Activo && t.MaxHospedes >= n_hospedes)
            .OrderBy(t => t.IdTipo)
            .ToListAsync(ct);

        var sinalPct = (decimal)await _config.GetIntAsync("sinal_percentagem", ct);
        var opcoes = new List<(decimal ValorTotal, object Payload)>();
        foreach (var t in tipos)
        {
            var disponiveis = porTipo.GetValueOrDefault(t.IdTipo, 0);
            if (disponiveis <= 0) continue;

            var extras = Math.Max(0, n_hospedes - t.Capacidade);
            if (extras > 0 && t.CamasSofa <= 0) continue;

            var conta = await _preco.CalcularPrecoDetalhadoAsync(t.IdTipo, data_entrada, data_saida, 0, extras, ct);
            var comsPt = t.TipoQuartoComodidades.Count > 0
                ? t.TipoQuartoComodidades.Select(tc => tc.Comodidade.NomePt).ToArray()
                : t.Comodidades.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            opcoes.Add((conta.total, new
            {
                id_tipo = t.IdTipo,
                designacao = t.Designacao,
                descricao = t.Descricao,
                capacidade = t.Capacidade,
                max_hospedes = t.MaxHospedes,
                camas_sofa = t.CamasSofa,
                area_m2 = t.AreaM2,
                n_quartos_dormir = t.NQuartosDormir,
                n_casas_banho = t.NCasasBanho,
                camas_resumo = TipoQuartoHelper.FormatarCamasResumo(t, false),
                vista = t.Vista,
                entrada_privativa = t.EntradaPrivativa,
                varanda = t.Varanda,
                jacuzzi = t.Jacuzzi,
                acesso_lounge_executivo = t.AcessoLoungeExecutivo,
                comodidades = comsPt,
                imagem = t.Imagem,
                galeria = TipoQuartoHelper.ParseGaleria(t),
                quartos_disponiveis = disponiveis,
                noites = conta.noites.Count,
                valor_total = conta.total,
                suplemento_extra = conta.suplemento_extra,
                sinal_valor = Math.Round(conta.total * (sinalPct / 100m), 0),
                noites_detalhe = conta.noites
            }));
        }

        return Ok(opcoes.OrderBy(o => o.ValorTotal).Select(o => o.Payload).ToList());
    }

    [HttpPost("reservas")]
    [EnableRateLimiting("public-booking")]
    public async Task<IActionResult> CriarReservaPublica(
        [FromBody] PublicReservaCreateDto dto,
        CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(dto.website))
            throw new DomainException(400, "Pedido inválido.");

        if (!ValidacaoRegras.NomeCompletoValido(dto.nome))
            throw new DomainException(400, "Indique o nome completo (mínimo 2 palavras, sem números).");
        if (string.IsNullOrWhiteSpace(dto.bi_passaporte) || dto.bi_passaporte.Trim().Length < 4)
            throw new DomainException(400, "Número de BI/Passaporte inválido.");
        if (!ValidacaoRegras.TelefoneValido(dto.telefone))
            throw new DomainException(400, "Formato de telefone inválido (use formato internacional, ex.: +244 923 000 000).");
        if (!EmailRegex().IsMatch(dto.email))
            throw new DomainException(400, "Endereço de e-mail inválido.");
        if (!ValidacaoRegras.MaiorDeIdade(dto.data_nascimento))
            throw new DomainException(400, "O hóspede titular deve ter pelo menos 18 anos.");

        var biNorm = dto.bi_passaporte.Trim().ToUpperInvariant();
        var cliente = await _db.Clientes.FirstOrDefaultAsync(c => c.BiPassaporte == biNorm, ct);
        if (cliente is null)
        {
            cliente = new Cliente
            {
                Nome = dto.nome.Trim(),
                TipoDocumento = string.IsNullOrWhiteSpace(dto.tipo_documento) ? "BI" : dto.tipo_documento.Trim(),
                BiPassaporte = biNorm,
                Nacionalidade = dto.nacionalidade.Trim(),
                DataNascimento = dto.data_nascimento,
                Telefone = dto.telefone.Trim(),
                Email = dto.email.Trim(),
                CidadeResidencia = dto.cidade_residencia?.Trim(),
                PaisResidencia = dto.pais_residencia?.Trim(),
                Empresa = dto.empresa?.Trim(),
                Nif = dto.nif?.Trim(),
                DataRegisto = DateTime.UtcNow,
                Activo = true
            };
            _db.Clientes.Add(cliente);
            await _db.SaveChangesAsync(ct);
        }
        else
        {
            var temRestricao = await _db.Restricoes.AnyAsync(r => r.IdCliente == cliente.IdCliente && r.Activo, ct);
            if (temRestricao)
                throw new DomainException(403, "Não foi possível concluir a reserva online. Por favor contacte a recepção.");

            cliente.Nome = dto.nome.Trim();
            cliente.Telefone = dto.telefone.Trim();
            cliente.Email = dto.email.Trim();
            await _db.SaveChangesAsync(ct);
        }

        var idempotencyKey = Request.Headers["Idempotency-Key"].FirstOrDefault();
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

        var createDto = new ReservaCreateDto(
            id_cliente: cliente.IdCliente,
            id_quarto: null,
            id_tipo: dto.id_tipo,
            data_entrada: dto.data_entrada,
            data_saida: dto.data_saida,
            n_hospedes: dto.n_adultos + dto.n_criancas,
            n_adultos: dto.n_adultos,
            n_criancas: dto.n_criancas,
            criancas_idades: dto.criancas_idades,
            estado: "pendente",
            origem: "site",
            pedidos_especiais: dto.pedidos_especiais,
            desconto_percentagem: 0,
            desconto_motivo: null,
            hora_chegada_prevista: dto.hora_chegada_prevista,
            preferencias: dto.preferencias,
            transfer_aeroporto: dto.transfer_aeroporto,
            voo_numero: dto.voo_numero,
            voo_hora_chegada: dto.voo_hora_chegada,
            aceite_politica: dto.aceite_politica,
            aceite_dados: dto.aceite_dados,
            metodo_sinal: dto.metodo_sinal,
            sinal_imediato: 0,
            observacoes_internas: null);

        var resOut = await _reservas.CriarReservaAsync(createDto, null, null, null, idempotencyKey, ip, dto.idioma, ct);
        var sinalPct = (decimal)await _config.GetIntAsync("sinal_percentagem", ct);
        var valorSinal = Math.Round(resOut.ValorTotal * (sinalPct / 100m), 0);

        return StatusCode(201, new PublicReservaOutDto(
            resOut.IdReserva,
            resOut.Codigo,
            resOut.Estado,
            resOut.Quarto?.TipoQuarto?.Designacao ?? "",
            resOut.Quarto?.Numero,
            resOut.DataEntrada,
            resOut.DataSaida,
            resOut.DataSaida.DayNumber - resOut.DataEntrada.DayNumber,
            resOut.NHospedes,
            resOut.NAdultos,
            resOut.NCriancas,
            resOut.ValorTotal,
            valorSinal,
            resOut.ExpiraEm,
            resOut.Cliente?.Nome ?? cliente.Nome,
            resOut.DataCriacao,
            _voucher.ConstruirUrlQr(resOut.Codigo),
            resOut.Idioma));
    }

    [HttpPost("reservas/{codigo}/comprovativo")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> UploadComprovativo(string codigo, IFormFile? ficheiro, CancellationToken ct)
    {
        if (ficheiro is null || ficheiro.Length == 0)
            throw new DomainException(400, "Ficheiro de comprovativo em falta.");
        if (ficheiro.Length > 5 * 1024 * 1024)
            throw new DomainException(400, "O comprovativo excede o tamanho máximo de 5 MB.");

        var ext = Path.GetExtension(ficheiro.FileName).ToLowerInvariant();
        if (ext is not (".pdf" or ".jpg" or ".jpeg" or ".png"))
            throw new DomainException(400, "Formato inválido. Aceites: PDF, JPG ou PNG.");

        var reserva = await _db.Reservas.FirstOrDefaultAsync(r => r.Codigo == codigo.Trim().ToUpperInvariant(), ct)
            ?? throw new DomainException(404, "Reserva não encontrada.");

        var dir = Path.Combine(AppContext.BaseDirectory, "uploads", "comprovativos");
        Directory.CreateDirectory(dir);
        var safeName = $"{reserva.Codigo}_{DateTime.UtcNow:yyyyMMddHHmmss}{ext}";
        var fullPath = Path.Combine(dir, safeName);

        await using (var fs = System.IO.File.Create(fullPath))
            await ficheiro.CopyToAsync(fs, ct);

        _audit.Registar(null, "comprovativo_carregado", "reserva", reserva.IdReserva, null, new { ficheiro = safeName },
            HttpContext.Connection.RemoteIpAddress?.ToString());
        await _db.SaveChangesAsync(ct);

        return Ok(new { mensagem = "Comprovativo recebido. A recepção irá validar e confirmar a sua reserva." });
    }

    [HttpGet("reservas/consultar")]
    [EnableRateLimiting("public-lookup")]
    public async Task<IActionResult> ConsultarReserva(
        [FromQuery] string codigo,
        [FromQuery] string? verificacao,
        [FromQuery] string? apelido,
        CancellationToken ct)
    {
        var verif = (verificacao ?? apelido ?? "").Trim();
        if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(verif))
            throw new DomainException(400, "Indique o código da reserva e o apelido ou telefone.");

        var reserva = await _db.Reservas
            .Include(r => r.Cliente)
            .Include(r => r.Quarto).ThenInclude(q => q.TipoQuarto)
            .FirstOrDefaultAsync(r => r.Codigo == codigo.Trim().ToUpperInvariant(), ct)
            ?? throw new DomainException(404, "Reserva não encontrada.");

        var verifLower = verif.ToLowerInvariant();
        var apelidoMatch = reserva.Cliente.Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(p => p.Equals(verifLower, StringComparison.OrdinalIgnoreCase));
        var telNorm = new string(verif.Where(char.IsDigit).ToArray());
        var clienteTelNorm = new string(reserva.Cliente.Telefone.Where(char.IsDigit).ToArray());
        var telMatch = telNorm.Length >= 6 && clienteTelNorm.EndsWith(telNorm, StringComparison.Ordinal);

        if (!apelidoMatch && !telMatch)
            throw new DomainException(403, "Dados de verificação inválidos.");

        var sinalPct = (decimal)await _config.GetIntAsync("sinal_percentagem", ct);
        var valorSinal = Math.Round(reserva.ValorTotal * (sinalPct / 100m), 0);

        return Ok(new PublicReservaOutDto(
            reserva.IdReserva,
            reserva.Codigo,
            reserva.Estado,
            reserva.Quarto.TipoQuarto.Designacao,
            reserva.Quarto.Numero,
            reserva.DataEntrada,
            reserva.DataSaida,
            reserva.DataSaida.DayNumber - reserva.DataEntrada.DayNumber,
            reserva.NHospedes,
            reserva.NAdultos,
            reserva.NCriancas,
            reserva.ValorTotal,
            valorSinal,
            reserva.ExpiraEm,
            reserva.Cliente.Nome,
            reserva.DataCriacao,
            _voucher.ConstruirUrlQr(reserva.Codigo),
            reserva.Idioma));
    }

    [HttpGet("reservas/verificar")]
    [EnableRateLimiting("public-lookup")]
    public async Task<IActionResult> VerificarQr([FromQuery] string codigo, [FromQuery] string t, CancellationToken ct)
    {
        if (!_voucher.VerificarTokenQr(codigo, t))
            throw new DomainException(403, "Código QR inválido ou adulterado.");

        var reserva = await _db.Reservas
            .Include(r => r.Cliente)
            .Include(r => r.Quarto).ThenInclude(q => q.TipoQuarto)
            .FirstOrDefaultAsync(r => r.Codigo == codigo.Trim().ToUpperInvariant(), ct)
            ?? throw new DomainException(404, "Reserva não encontrada.");

        return Ok(new PublicQrVerificarOutDto(
            valido: reserva.Estado is not ("cancelada" or "no_show"),
            codigo: reserva.Codigo,
            estado: reserva.Estado,
            titular_mascarado: AuditService.MascararNomePublico(reserva.Cliente.Nome),
            tipo_quarto: reserva.Quarto.TipoQuarto.Designacao,
            data_entrada: reserva.DataEntrada,
            data_saida: reserva.DataSaida));
    }

    [HttpGet("reservas/{codigo}/rotulo")]
    [EnableRateLimiting("public-lookup")]
    public async Task<IActionResult> ObterRotuloPublicoHtml(
        string codigo,
        [FromQuery] string? apelido,
        [FromQuery] string? verificacao,
        [FromQuery] string lang = "pt",
        [FromQuery] string formato = "a5",
        CancellationToken ct = default)
    {
        var reserva = await ValidarAcessoRotuloPublicoAsync(codigo, verificacao ?? apelido ?? "", ct);
        var html = await _voucher.RenderizarHtmlAsync(reserva, lang, formato, ct);
        return Content(html, "text/html; charset=utf-8");
    }

    [HttpGet("reservas/{codigo}/rotulo.pdf")]
    [EnableRateLimiting("public-lookup")]
    public async Task<IActionResult> ObterRotuloPublicoPdf(
        string codigo,
        [FromQuery] string? apelido,
        [FromQuery] string? verificacao,
        [FromQuery] string lang = "pt",
        [FromQuery] string formato = "a5",
        CancellationToken ct = default)
    {
        var reserva = await ValidarAcessoRotuloPublicoAsync(codigo, verificacao ?? apelido ?? "", ct);
        var pdf = await _voucher.RenderizarPdfAsync(reserva, lang, formato, ct);
        return File(pdf, "application/pdf", $"voucher-{reserva.Codigo}.pdf");
    }

    [HttpPost("newsletter")]
    public async Task<IActionResult> SubscreverNewsletter([FromBody] NewsletterCreateDto dto, CancellationToken ct)
    {
        if (!dto.consentimento)
            throw new DomainException(400, "É necessário aceitar a política de privacidade.");
        if (!EmailRegex().IsMatch(dto.email))
            throw new DomainException(400, "Endereço de e-mail inválido.");

        var emailNorm = dto.email.Trim().ToLowerInvariant();
        if (!await _db.Newsletters.AnyAsync(n => n.Email == emailNorm, ct))
        {
            _db.Newsletters.Add(new NewsletterSubscricao
            {
                Email = emailNorm,
                Consentimento = true,
                Data = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(ct);
        }

        return Ok(new { mensagem = "Subscrição confirmada com sucesso." });
    }

    [HttpPost("contacto")]
    public async Task<IActionResult> EnviarContacto([FromBody] ContactoCreateDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.nome) || string.IsNullOrWhiteSpace(dto.assunto) || string.IsNullOrWhiteSpace(dto.mensagem))
            throw new DomainException(400, "Preencha todos os campos obrigatórios.");
        if (!EmailRegex().IsMatch(dto.email))
            throw new DomainException(400, "Endereço de e-mail inválido.");

        _db.MensagensContacto.Add(new MensagemContacto
        {
            Nome = dto.nome.Trim(),
            Email = dto.email.Trim().ToLowerInvariant(),
            Assunto = dto.assunto.Trim(),
            Mensagem = dto.mensagem.Trim(),
            Data = DateTime.UtcNow,
            Lida = false
        });
        await _db.SaveChangesAsync(ct);

        return Ok(new { mensagem = "Mensagem recebida. A nossa equipa responderá brevemente." });
    }

    private async Task<Reserva> ValidarAcessoRotuloPublicoAsync(string codigo, string verificacao, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(verificacao))
            throw new DomainException(403, "Indique o apelido ou telefone para descarregar o rótulo.");

        var reserva = await _db.Reservas
            .Include(r => r.Cliente)
            .Include(r => r.Quarto).ThenInclude(q => q.TipoQuarto)
            .Include(r => r.Pagamentos)
            .FirstOrDefaultAsync(r => r.Codigo == codigo.Trim().ToUpperInvariant(), ct)
            ?? throw new DomainException(404, "Reserva não encontrada.");

        var verif = verificacao.Trim();
        var apelidoMatch = reserva.Cliente.Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(p => p.Equals(verif, StringComparison.OrdinalIgnoreCase));
        var telNorm = new string(verif.Where(char.IsDigit).ToArray());
        var clienteTelNorm = new string(reserva.Cliente.Telefone.Where(char.IsDigit).ToArray());
        var telMatch = telNorm.Length >= 6 && clienteTelNorm.EndsWith(telNorm, StringComparison.Ordinal);

        if (!apelidoMatch && !telMatch)
            throw new DomainException(403, "Verificação inválida para este rótulo.");

        return reserva;
    }

    // --- JOOL CHOCOLATE, VIAGENS & EVENTOS (SECÇÃO 15) ---

    [HttpGet("jool/produtos")]
    public async Task<IActionResult> ListarProdutosJool([FromQuery] string? categoria, CancellationToken ct)
        => Ok(await _jool.ListarProdutosActivosAsync(categoria, ct));

    [HttpPost("jool/encomendas")]
    [EnableRateLimiting("public-booking")]
    public async Task<IActionResult> CriarEncomendaJool([FromBody] PublicJoolEncomendaDto dto, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(dto.website))
            return Ok(new { codigo = "JOOL-OK", mensagem = "Pedido recebido." });

        if (string.IsNullOrWhiteSpace(dto.nome) || !ValidacaoRegras.TelefoneValido(dto.telefone) || !EmailRegex().IsMatch(dto.email))
            throw new DomainException(400, "Preencha nome, telefone e e-mail válidos.");

        var idemp = Request.Headers["Idempotency-Key"].FirstOrDefault();
        var res = await _jool.CriarEncomendaAsync(new JoolEncomendaCreateInput(
            dto.nome, dto.telefone, dto.email, dto.tipo_entrega, dto.morada,
            dto.data_pretendida, dto.mensagem_cartao, dto.consentimento, dto.itens, idemp, dto.idioma), ct);

        return StatusCode(201, new { codigo = res.codigo, total = res.total, mensagem = res.mensagem });
    }

    [HttpPost("boutique/marcacoes")]
    [EnableRateLimiting("public-booking")]
    public async Task<IActionResult> CriarMarcacaoBoutique([FromBody] PublicBoutiqueMarcacaoDto dto, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(dto.website))
            return Ok(new { codigo = "BTQ-OK", mensagem = "Marcação recebida." });

        if (string.IsNullOrWhiteSpace(dto.nome) || !ValidacaoRegras.TelefoneValido(dto.telefone) || !EmailRegex().IsMatch(dto.email))
            throw new DomainException(400, "Preencha nome, telefone e e-mail válidos.");

        var idemp = Request.Headers["Idempotency-Key"].FirstOrDefault();
        var codigo = await _jool.CriarMarcacaoBoutiqueAsync(new BoutiqueMarcacaoCreateInput(
            dto.nome, dto.telefone, dto.email, dto.data_hora, dto.n_pessoas,
            dto.tipo, dto.consentimento, idemp, dto.idioma), ct);

        return StatusCode(201, new { codigo, mensagem = "Marcação registada com sucesso. Aguarde a confirmação da boutique." });
    }

    [HttpPost("viagens/pedidos")]
    [EnableRateLimiting("public-booking")]
    public async Task<IActionResult> CriarPedidoViagem([FromBody] PublicViagemPedidoDto dto, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(dto.website))
            return Ok(new { codigo = "VIA-OK", mensagem = "Pedido recebido." });

        if (!dto.consentimento)
            throw new DomainException(400, "É necessário aceitar o consentimento de dados.");
        if (string.IsNullOrWhiteSpace(dto.nome) || !ValidacaoRegras.TelefoneValido(dto.telefone) || !EmailRegex().IsMatch(dto.email))
            throw new DomainException(400, "Preencha nome, telefone e e-mail válidos.");
        if (string.IsNullOrWhiteSpace(dto.destino))
            throw new DomainException(400, "Indique o destino pretendido.");
        if (dto.n_viajantes < 1)
            throw new DomainException(400, "O número de viajantes deve ser pelo menos 1.");

        var idemp = Request.Headers["Idempotency-Key"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(idemp))
        {
            var ex = await _db.ViagensPedidos.AsNoTracking().FirstOrDefaultAsync(v => v.IdempotencyKey == idemp, ct);
            if (ex is not null)
                return Ok(new { codigo = ex.Codigo, mensagem = "Pedido já registado." });
        }

        var strategy = _db.Database.CreateExecutionStrategy();
        var codigo = await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var cod = await _reservas.GerarCodigoSequencialAsync("VIA", DateTime.UtcNow.Year, ct);
            var ped = new ViagemPedido
            {
                Codigo = cod,
                Nome = dto.nome.Trim(),
                Telefone = dto.telefone.Trim(),
                Email = dto.email.Trim().ToLowerInvariant(),
                ServicosJson = JsonSerializer.Serialize(dto.servicos ?? []),
                Destino = dto.destino.Trim(),
                DataPartida = dto.data_partida,
                DataRegresso = dto.data_regresso,
                NViajantes = dto.n_viajantes,
                OrcamentoAproximado = dto.orcamento_aproximado?.Trim(),
                Mensagem = dto.mensagem?.Trim(),
                Consentimento = true,
                Estado = "novo",
                IdempotencyKey = idemp,
                DataCriacao = DateTime.UtcNow
            };
            _db.ViagensPedidos.Add(ped);
            await _db.SaveChangesAsync(ct);
            _audit.Registar(null, "viagem.pedido_criado", "viagem_pedido", ped.IdPedido, null, new { ped.Codigo, ped.Destino });
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return cod;
        });

        await _notif.EnviarAsync("viagem_pedido_recebido", dto.email, dto.idioma, new() { ["codigo"] = codigo }, ct);
        return StatusCode(201, new { codigo, mensagem = "Pedido de roteiro registado. Um consultor entrará em contacto brevemente." });
    }

    [HttpGet("eventos/salas")]
    public async Task<IActionResult> ListarSalasEventos(CancellationToken ct)
    {
        var salas = await _db.EventoSalas
            .Include(s => s.Capacidades)
            .AsNoTracking()
            .Where(s => s.Activo)
            .OrderByDescending(s => s.AreaM2)
            .ToListAsync(ct);

        return Ok(salas.Select(s => new
        {
            id_sala = s.IdSala,
            nome = s.Nome,
            area_m2 = s.AreaM2,
            descricao_pt = s.DescricaoPt,
            descricao_en = s.DescricaoEn,
            imagem = s.Imagem,
            capacidades = s.Capacidades.ToDictionary(c => c.Formato, c => c.Capacidade)
        }));
    }

    [HttpPost("eventos/pedidos")]
    [EnableRateLimiting("public-booking")]
    public async Task<IActionResult> CriarPedidoEvento([FromBody] PublicEventoPedidoDto dto, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(dto.website))
            return Ok(new { codigo = "EVT-OK", mensagem = "Pedido recebido." });

        if (!dto.consentimento)
            throw new DomainException(400, "É necessário aceitar o consentimento de dados.");
        if (string.IsNullOrWhiteSpace(dto.nome) || !ValidacaoRegras.TelefoneValido(dto.telefone) || !EmailRegex().IsMatch(dto.email))
            throw new DomainException(400, "Preencha nome, telefone e e-mail válidos.");

        var minData = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7);
        if (dto.data_evento < minData)
            throw new DomainException(400, "A data do evento deve ter uma antecedência mínima de 7 dias.");
        if (dto.hora_fim <= dto.hora_inicio)
            throw new DomainException(400, "A hora de fim deve ser posterior à hora de início.");
        if (dto.n_pessoas < 1)
            throw new DomainException(400, "O número de participantes deve ser pelo menos 1.");

        var idemp = Request.Headers["Idempotency-Key"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(idemp))
        {
            var ex = await _db.EventoPedidos.AsNoTracking().FirstOrDefaultAsync(e => e.IdempotencyKey == idemp, ct);
            if (ex is not null)
                return Ok(new { codigo = ex.Codigo, mensagem = "Pedido já registado." });
        }

        string? avisoConflito = null;
        if (dto.id_sala.HasValue)
        {
            var sala = await _db.EventoSalas.Include(s => s.Capacidades).FirstOrDefaultAsync(s => s.IdSala == dto.id_sala.Value && s.Activo, ct)
                ?? throw new DomainException(404, "Sala não encontrada.");

            var fmt = string.IsNullOrWhiteSpace(dto.formato) ? "teatro" : dto.formato.Trim().ToLowerInvariant();
            var capSala = sala.Capacidades.FirstOrDefault(c => c.Formato == fmt)?.Capacidade
                ?? sala.Capacidades.Max(c => c.Capacidade);

            if (dto.n_pessoas > capSala)
            {
                var maiores = await _db.EventoSalas.Include(s => s.Capacidades)
                    .Where(s => s.Activo && s.Capacidades.Any(c => c.Formato == fmt && c.Capacidade >= dto.n_pessoas))
                    .Select(s => s.Nome)
                    .ToListAsync(ct);

                var sug = maiores.Count > 0
                    ? $" Salas compatíveis para {dto.n_pessoas} pessoas ({fmt}): {string.Join(", ", maiores)}."
                    : " Nenhuma sala comporta este número de participantes neste formato.";
                throw new DomainException(400, $"A sala '{sala.Nome}' tem capacidade máxima de {capSala} pessoas no formato {fmt}.{sug}");
            }

            var sobreposto = await _db.EventoPedidos.AnyAsync(e =>
                e.IdSala == dto.id_sala.Value &&
                e.DataEvento == dto.data_evento &&
                e.Estado == "confirmado" &&
                e.HoraInicio < dto.hora_fim &&
                e.HoraFim > dto.hora_inicio, ct);

            if (sobreposto)
                avisoConflito = "Nota: existe já um evento confirmado nesta sala nesse horário; a nossa equipa verificará alternativas.";
        }

        var strategy = _db.Database.CreateExecutionStrategy();
        var codigo = await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var cod = await _reservas.GerarCodigoSequencialAsync("EVT", DateTime.UtcNow.Year, ct);
            var ped = new EventoPedido
            {
                Codigo = cod,
                Nome = dto.nome.Trim(),
                Empresa = dto.empresa?.Trim(),
                Telefone = dto.telefone.Trim(),
                Email = dto.email.Trim().ToLowerInvariant(),
                TipoEvento = dto.tipo_evento,
                IdSala = dto.id_sala,
                DataEvento = dto.data_evento,
                HoraInicio = dto.hora_inicio,
                HoraFim = dto.hora_fim,
                NPessoas = dto.n_pessoas,
                ServicosJson = JsonSerializer.Serialize(dto.servicos ?? []),
                Mensagem = dto.mensagem?.Trim(),
                Consentimento = true,
                Estado = "novo",
                IdempotencyKey = idemp,
                DataCriacao = DateTime.UtcNow
            };
            _db.EventoPedidos.Add(ped);
            await _db.SaveChangesAsync(ct);
            _audit.Registar(null, "evento.pedido_criado", "evento_pedido", ped.IdPedido, null, new { ped.Codigo, ped.DataEvento, ped.NPessoas });
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return cod;
        });

        await _notif.EnviarAsync("evento_pedido_recebido", dto.email, dto.idioma, new() { ["codigo"] = codigo }, ct);
        return StatusCode(201, new { codigo, aviso = avisoConflito, mensagem = "Pedido de proposta registado com sucesso." });
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled)]
    private static partial Regex EmailRegex();
}
