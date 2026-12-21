using System.Text;
using FluentValidation;
using HotelGest.Core.Exceptions;
using HotelGest.Reservas.Data;
using HotelGest.Reservas.Dtos;
using HotelGest.Reservas.Entities;
using HotelGest.Reservas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelGest.Reservas.Controllers;

[ApiController]
[Route("api/reservas")]
[Tags("M1 - Reservas e Recepção")]
public sealed class ReservasController : ControllerBase
{
    private readonly ReservasDbContext _db;
    private readonly ReservasService _svc;
    private readonly ConfigService _cfg;
    private readonly PrecoService _preco;
    private readonly DisponibilidadeService _disp;
    private readonly AuditService _audit;
    private readonly VoucherService _voucher;
    private readonly NightAuditService _nightAudit;
    private readonly INotificationService _notif;
    private readonly IValidator<ClienteCreateDto> _clienteValidator;
    private readonly IValidator<ReservaCreateDto> _reservaValidator;

    public ReservasController(
        ReservasDbContext db,
        ReservasService svc,
        ConfigService cfg,
        PrecoService preco,
        DisponibilidadeService disp,
        AuditService audit,
        VoucherService voucher,
        NightAuditService nightAudit,
        INotificationService notif,
        IValidator<ClienteCreateDto> clienteValidator,
        IValidator<ReservaCreateDto> reservaValidator)
    {
        _db = db;
        _svc = svc;
        _cfg = cfg;
        _preco = preco;
        _disp = disp;
        _audit = audit;
        _voucher = voucher;
        _nightAudit = nightAudit;
        _notif = notif;
        _clienteValidator = clienteValidator;
        _reservaValidator = reservaValidator;
    }

    private int IdUtilizador => int.TryParse(User.FindFirst("id_utilizador")?.Value, out var id) ? id : 0;
    private int IdFuncionario => IdUtilizador;
    private string Perfil => User.FindFirst("perfil")?.Value ?? "";
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    private static ReservaOutDto MapReserva(Reserva r, bool mascarar = false)
    {
        var bi = r.Cliente?.BiPassaporte;
        if (mascarar && bi is not null) bi = AuditService.MascararDocumento(bi);
        return new ReservaOutDto(
            r.IdReserva, r.Codigo, r.IdCliente, r.Cliente?.Nome, bi,
            r.IdQuarto, r.Quarto?.Numero, r.Quarto?.TipoQuarto?.Designacao,
            r.DataEntrada, r.DataSaida, r.NHospedes, r.NAdultos, r.NCriancas,
            r.Estado, r.ValorTotal, r.DataCriacao, r.IdFuncionario, r.Origem,
            r.PedidosEspeciais, r.DescontoPercentagem, r.DescontoMotivo,
            r.DescontoAprovado, r.ExpiraEm, r.MetodoSinal, r.TransferAeroporto, r.VooNumero);
    }

    // CONFIGURAÇÕES (Secção 11.1)
    [Authorize(Roles = "gestor,administrador")]
    [HttpGet("configuracoes")]
    public async Task<IActionResult> ListarConfiguracoes(CancellationToken ct)
        => Ok(await _db.Configuracoes.OrderBy(c => c.Chave).Select(c => new ConfiguracaoDto(c.Chave, c.Valor, c.Descricao, c.Tipo)).ToListAsync(ct));

    [Authorize(Roles = "gestor,administrador")]
    [HttpPut("configuracoes/{chave}")]
    public async Task<IActionResult> ActualizarConfiguracao(string chave, [FromBody] ConfiguracaoUpdateDto dto, CancellationToken ct)
    {
        var antigo = await _db.Configuracoes.AsNoTracking().FirstOrDefaultAsync(c => c.Chave == chave, ct);
        var updated = await _cfg.SetAsync(chave, dto.valor, ct);
        _audit.Registar(IdUtilizador, "configuracao.actualizada", "configuracao_hotel", null,
            antigo is not null ? new { valor = antigo.Valor } : null, new { chave, valor = dto.valor }, Ip);
        await _db.SaveChangesAsync(ct);
        return Ok(new ConfiguracaoDto(updated.Chave, updated.Valor, updated.Descricao, updated.Tipo));
    }

    // PAINEL
    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("painel")]
    public async Task<IActionResult> ObterPainel(CancellationToken ct)
    {
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        var total = await _db.Quartos.CountAsync(q => q.Activo, ct);
        var livres = await _db.Quartos.CountAsync(q => q.Activo && q.Estado == "livre", ct);
        var ocupados = await _db.Quartos.CountAsync(q => q.Activo && q.Estado == "ocupado", ct);
        var porLimpar = await _db.Quartos.CountAsync(q => q.Activo && q.Estado == "por_limpar", ct);
        var manutencao = await _db.Quartos.CountAsync(q => q.Activo && q.Estado == "manutencao", ct);
        var pendentes = await _db.Reservas.CountAsync(r => r.Estado == "pendente", ct);

        var chegadas = await _db.Reservas.Include(r => r.Cliente).Include(r => r.Quarto).ThenInclude(q => q.TipoQuarto)
            .Where(r => r.DataEntrada == hoje && (r.Estado == "pendente" || r.Estado == "confirmada"))
            .OrderBy(r => r.Codigo).ToListAsync(ct);

        var partidas = await _db.Reservas.Include(r => r.Cliente).Include(r => r.Quarto).ThenInclude(q => q.TipoQuarto)
            .Where(r => r.DataSaida == hoje && r.Estado == "em_curso")
            .OrderBy(r => r.Codigo).ToListAsync(ct);

        var semana = new List<object>();
        for (var i = 0; i < 7; i++)
        {
            var dia = hoje.AddDays(i);
            var res = await _db.Reservas
                .Where(r => (r.Estado == "confirmada" || r.Estado == "em_curso" || r.Estado == "pendente") && r.DataEntrada <= dia && r.DataSaida > dia)
                .Select(r => r.IdQuarto).Distinct().CountAsync(ct);
            var taxaDia = total > 0 ? Math.Round(res * 100.0 / total, 1) : 0.0;
            semana.Add(new { data = dia.ToString("yyyy-MM-dd"), ocupados = res, taxa = taxaDia });
        }

        return Ok(new
        {
            total_quartos = total,
            livres,
            ocupados,
            por_limpar = porLimpar,
            manutencao,
            reservas_pendentes = pendentes,
            taxa_ocupacao = total > 0 ? Math.Round(ocupados * 100.0 / total, 1) : 0.0,
            chegadas_hoje = chegadas.Select(r => MapReserva(r, true)).ToList(),
            partidas_hoje = partidas.Select(r => MapReserva(r, true)).ToList(),
            ocupacao_semana = semana
        });
    }

    // CLIENTES
    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("clientes")]
    public async Task<IActionResult> ListarClientes([FromQuery] string? q, [FromQuery] bool mascarar = true, [FromQuery] int page = 1, [FromQuery] int page_size = 10, CancellationToken ct = default)
    {
        var query = _db.Clientes.AsNoTracking().Where(c => c.Activo);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim().ToLower();
            query = query.Where(c => c.Nome.ToLower().Contains(t) || c.BiPassaporte.ToLower().Contains(t) || c.Telefone.ToLower().Contains(t) || c.Email.ToLower().Contains(t));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(c => c.IdCliente).Skip((page - 1) * page_size).Take(page_size).ToListAsync(ct);
        var outItems = items.Select(c => new ClienteOutDto(
            c.IdCliente, c.Nome, c.TipoDocumento,
            mascarar ? AuditService.MascararDocumento(c.BiPassaporte) : c.BiPassaporte,
            c.Nacionalidade, c.DataNascimento,
            mascarar ? AuditService.MascararTelefone(c.Telefone) : c.Telefone,
            c.Email, c.DataRegisto, c.Activo)).ToList();

        return Ok(new PaginatedResponseDto<ClienteOutDto>(outItems, total, page, page_size));
    }

    [Authorize(Roles = "recepcionista,gestor")]
    [HttpPost("clientes")]
    public async Task<IActionResult> CriarCliente([FromBody] ClienteCreateDto dto, CancellationToken ct)
    {
        var val = await _clienteValidator.ValidateAsync(dto, ct);
        if (!val.IsValid) return BadRequest(new { detail = val.Errors[0].ErrorMessage });

        var bi = dto.bi_passaporte.Trim();
        if (await _db.Clientes.AnyAsync(c => c.BiPassaporte == bi, ct))
            return Conflict(new { detail = "Já existe um cliente registado com este BI/Passaporte." });

        var c = new Cliente
        {
            Nome = dto.nome.Trim(),
            TipoDocumento = dto.tipo_documento ?? "BI",
            BiPassaporte = bi,
            Nacionalidade = dto.nacionalidade.Trim(),
            DataNascimento = dto.data_nascimento,
            Telefone = dto.telefone.Trim(),
            Email = dto.email ?? "",
            CidadeResidencia = dto.cidade_residencia,
            PaisResidencia = dto.pais_residencia,
            Empresa = dto.empresa,
            Nif = dto.nif,
        };
        _db.Clientes.Add(c);
        await _db.SaveChangesAsync(ct);
        return StatusCode(201, new ClienteOutDto(c.IdCliente, c.Nome, c.TipoDocumento, c.BiPassaporte, c.Nacionalidade, c.DataNascimento, c.Telefone, c.Email, c.DataRegisto, c.Activo));
    }

    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("clientes/{id_cliente:int}/historico")]
    public async Task<IActionResult> HistoricoCliente(int id_cliente, CancellationToken ct)
    {
        var c = await _db.Clientes.AsNoTracking().FirstOrDefaultAsync(x => x.IdCliente == id_cliente, ct);
        if (c is null) return NotFound(new { detail = "Cliente não encontrado." });

        var reservas = await _db.Reservas.Include(r => r.Quarto).ThenInclude(q => q.TipoQuarto).Include(r => r.Cliente)
            .Where(r => r.IdCliente == id_cliente).OrderByDescending(r => r.DataEntrada).ToListAsync(ct);

        var hosps = await _db.Hospedagens.Include(h => h.Quarto).ThenInclude(q => q.TipoQuarto).Include(h => h.Reserva).Include(h => h.Cliente)
            .Where(h => h.IdCliente == id_cliente).OrderByDescending(h => h.DataCheckin).ToListAsync(ct);

        var rest = await _db.Restricoes.Where(r => r.IdCliente == id_cliente && r.Activo).ToListAsync(ct);

        return Ok(new
        {
            cliente = new ClienteOutDto(c.IdCliente, c.Nome, c.TipoDocumento, c.BiPassaporte, c.Nacionalidade, c.DataNascimento, c.Telefone, c.Email, c.DataRegisto, c.Activo),
            reservas = reservas.Select(r => MapReserva(r)).ToList(),
            hospedagens = hosps.Select(h => new
            {
                id_hospedagem = h.IdHospedagem,
                id_reserva = h.IdReserva,
                reserva_codigo = h.Reserva?.Codigo,
                id_cliente = h.IdCliente,
                cliente_nome = h.Cliente.Nome,
                id_quarto = h.IdQuarto,
                quarto_numero = h.Quarto.Numero,
                tipo_designacao = h.Quarto.TipoQuarto.Designacao,
                data_checkin = h.DataCheckin,
                data_checkout = h.DataCheckout,
                estado = h.Estado,
                id_funcionario = h.IdFuncionario
            }).ToList(),
            restricoes_activas = rest.Select(x => new { id = x.Id, id_cliente = x.IdCliente, motivo = x.Motivo, data = x.Data, activo = x.Activo }).ToList()
        });
    }

    // TIPOS DE QUARTO, COMODIDADES, TARIFAS E QUARTOS
    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("comodidades")]
    public async Task<IActionResult> ListarComodidades(CancellationToken ct)
    {
        var list = await _db.Comodidades.AsNoTracking().OrderBy(c => c.IdComodidade).ToListAsync(ct);
        return Ok(list.Select(c => new ComodidadeDto(c.IdComodidade, c.Codigo, c.NomePt, c.NomeEn, c.Categoria)));
    }

    private static TipoQuartoOutDto MapTipoQuarto(TipoQuarto t)
    {
        var fotosOrdenadas = t.Fotos
            .GroupBy(f => f.HashConteudo)
            .Select(g => g.First())
            .OrderByDescending(f => f.Principal)
            .ThenBy(f => f.Ordem)
            .ThenBy(f => f.IdFoto)
            .Select(f => new TipoQuartoFotoDto(f.IdFoto, f.IdTipo, f.Caminho, f.LegendaPt, f.LegendaEn, f.Categoria, f.Ordem, f.Principal, f.HashConteudo))
            .ToList();

        var galeria = fotosOrdenadas.Count > 0
            ? fotosOrdenadas.Select(f => f.caminho).ToArray()
            : TipoQuartoHelper.ParseGaleria(t);

        return new(
            t.IdTipo, t.Designacao, t.Descricao, t.Capacidade, t.MaxHospedes, t.AreaM2,
            t.NQuartosDormir, t.NCasasBanho, t.CamasJson, TipoQuartoHelper.FormatarCamasResumo(t, false),
            t.CamasSofa, t.Vista, t.EntradaPrivativa, t.Varanda, t.Jacuzzi, t.AcessoLoungeExecutivo,
            t.SalaEstar, t.SalaJantar, t.Kitchenette, t.Comodidades,
            t.TipoQuartoComodidades.Select(tc => tc.Comodidade.Codigo).ToList(),
            t.Imagem, galeria, fotosOrdenadas, t.Activo,
            t.Tarifas.Select(x => new TarifaOutDto(x.IdTarifa, x.IdTipo, x.PrecoNoite, x.DataInicio, x.DataFim, x.Epoca)).ToList());
    }

    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("tipos-quarto")]
    public async Task<IActionResult> ListarTiposQuarto(CancellationToken ct)
    {
        var tipos = await _db.TiposQuarto
            .Include(t => t.Tarifas)
            .Include(t => t.Fotos)
            .Include(t => t.TipoQuartoComodidades).ThenInclude(tc => tc.Comodidade)
            .Where(t => t.Activo)
            .OrderBy(t => t.IdTipo)
            .ToListAsync(ct);
        return Ok(tipos.Select(MapTipoQuarto));
    }

    [Authorize(Roles = "gestor,administrador")]
    [HttpPost("tipos-quarto")]
    public async Task<IActionResult> CriarTipoQuarto([FromBody] TipoQuartoCreateDto dto, CancellationToken ct)
    {
        TipoQuartoHelper.ValidarCamasJson(dto.camas_json);
        var maxHosp = dto.max_hospedes ?? (dto.capacidade + dto.camas_sofa);
        if (maxHosp < dto.capacidade)
            return BadRequest(new { detail = "max_hospedes deve ser igual ou superior à capacidade." });

        var tipo = new TipoQuarto
        {
            Designacao = dto.designacao.Trim(),
            Descricao = dto.descricao.Trim(),
            Capacidade = dto.capacidade,
            MaxHospedes = maxHosp,
            AreaM2 = dto.area_m2,
            NQuartosDormir = dto.n_quartos_dormir,
            NCasasBanho = dto.n_casas_banho,
            CamasJson = dto.camas_json,
            CamasSofa = dto.camas_sofa,
            Vista = dto.vista,
            EntradaPrivativa = dto.entrada_privativa,
            Varanda = dto.varanda,
            Jacuzzi = dto.jacuzzi,
            AcessoLoungeExecutivo = dto.acesso_lounge_executivo,
            SalaEstar = dto.sala_estar,
            SalaJantar = dto.sala_jantar,
            Kitchenette = dto.kitchenette,
            Comodidades = dto.comodidades,
            Imagem = dto.imagem,
            GaleriaJson = System.Text.Json.JsonSerializer.Serialize(dto.galeria ?? [dto.imagem]),
            Activo = true
        };
        _db.TiposQuarto.Add(tipo);
        await _db.SaveChangesAsync(ct);

        if (dto.comodidades_codigos is { Count: > 0 })
        {
            var coms = await _db.Comodidades.Where(c => dto.comodidades_codigos.Contains(c.Codigo)).ToListAsync(ct);
            foreach (var c in coms)
                _db.TipoQuartoComodidades.Add(new TipoQuartoComodidade { IdTipo = tipo.IdTipo, IdComodidade = c.IdComodidade });
            await _db.SaveChangesAsync(ct);
        }

        await _db.Entry(tipo).Collection(t => t.TipoQuartoComodidades).Query().Include(tc => tc.Comodidade).LoadAsync(ct);
        return StatusCode(201, MapTipoQuarto(tipo));
    }

    [Authorize(Roles = "gestor,administrador")]
    [HttpPut("tipos-quarto/{id_tipo:int}")]
    public async Task<IActionResult> ActualizarTipoQuarto(int id_tipo, [FromBody] TipoQuartoUpdateDto dto, CancellationToken ct)
    {
        var t = await _db.TiposQuarto
            .Include(x => x.Tarifas)
            .Include(x => x.TipoQuartoComodidades).ThenInclude(tc => tc.Comodidade)
            .FirstOrDefaultAsync(x => x.IdTipo == id_tipo, ct);
        if (t is null) return NotFound(new { detail = "Tipo de suíte não encontrado." });

        if (dto.camas_json is not null)
        {
            TipoQuartoHelper.ValidarCamasJson(dto.camas_json);
            t.CamasJson = dto.camas_json;
        }
        if (dto.designacao is not null) t.Designacao = dto.designacao.Trim();
        if (dto.descricao is not null) t.Descricao = dto.descricao.Trim();
        if (dto.capacidade.HasValue) t.Capacidade = dto.capacidade.Value;
        if (dto.camas_sofa.HasValue) t.CamasSofa = dto.camas_sofa.Value;
        if (dto.max_hospedes.HasValue) t.MaxHospedes = dto.max_hospedes.Value;
        if (t.MaxHospedes < t.Capacidade)
            return BadRequest(new { detail = "max_hospedes deve ser igual ou superior à capacidade." });
        if (dto.area_m2.HasValue) t.AreaM2 = dto.area_m2.Value;
        if (dto.n_quartos_dormir.HasValue) t.NQuartosDormir = dto.n_quartos_dormir.Value;
        if (dto.n_casas_banho.HasValue) t.NCasasBanho = dto.n_casas_banho.Value;
        if (dto.vista is not null) t.Vista = dto.vista;
        if (dto.entrada_privativa.HasValue) t.EntradaPrivativa = dto.entrada_privativa.Value;
        if (dto.varanda.HasValue) t.Varanda = dto.varanda.Value;
        if (dto.jacuzzi.HasValue) t.Jacuzzi = dto.jacuzzi.Value;
        if (dto.acesso_lounge_executivo.HasValue) t.AcessoLoungeExecutivo = dto.acesso_lounge_executivo.Value;
        if (dto.sala_estar.HasValue) t.SalaEstar = dto.sala_estar.Value;
        if (dto.sala_jantar.HasValue) t.SalaJantar = dto.sala_jantar.Value;
        if (dto.kitchenette.HasValue) t.Kitchenette = dto.kitchenette.Value;
        if (dto.comodidades is not null) t.Comodidades = dto.comodidades;
        if (dto.imagem is not null) t.Imagem = dto.imagem;
        if (dto.galeria is not null) t.GaleriaJson = System.Text.Json.JsonSerializer.Serialize(dto.galeria);

        if (dto.comodidades_codigos is not null)
        {
            var antigas = await _db.TipoQuartoComodidades.Where(x => x.IdTipo == id_tipo).ToListAsync(ct);
            _db.TipoQuartoComodidades.RemoveRange(antigas);
            var novas = await _db.Comodidades.Where(c => dto.comodidades_codigos.Contains(c.Codigo)).ToListAsync(ct);
            foreach (var c in novas)
                _db.TipoQuartoComodidades.Add(new TipoQuartoComodidade { IdTipo = id_tipo, IdComodidade = c.IdComodidade });
        }

        await _db.SaveChangesAsync(ct);
        await _db.Entry(t).Collection(x => x.TipoQuartoComodidades).Query().Include(tc => tc.Comodidade).LoadAsync(ct);
        return Ok(MapTipoQuarto(t));
    }

    [Authorize(Roles = "gestor,administrador")]
    [HttpPost("tipos-quarto/{id_tipo:int}/fotos")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> UploadFotoTipo(
        int id_tipo,
        IFormFile? ficheiro,
        List<IFormFile>? ficheiros,
        [FromForm] string? categoria,
        [FromForm] string? legenda_pt,
        [FromForm] string? legenda_en,
        CancellationToken ct = default)
    {
        var lista = new List<IFormFile>();
        if (ficheiros is { Count: > 0 }) lista.AddRange(ficheiros);
        if (ficheiro is not null) lista.Add(ficheiro);
        if (lista.Count == 0)
            return BadRequest(new { detail = "Ficheiro de imagem em falta." });

        var t = await _db.TiposQuarto.Include(x => x.Fotos).FirstOrDefaultAsync(x => x.IdTipo == id_tipo, ct);
        if (t is null) return NotFound(new { detail = "Tipo de suíte não encontrado." });

        var cat = string.IsNullOrWhiteSpace(categoria) ? "quarto" : categoria.Trim().ToLowerInvariant();
        var dir = Path.Combine(AppContext.BaseDirectory, "uploads", "suites", id_tipo.ToString());
        Directory.CreateDirectory(dir);

        var maxOrdem = t.Fotos.Count > 0 ? t.Fotos.Max(f => f.Ordem) : 0;
        var adicionadas = new List<TipoQuartoFotoDto>();

        foreach (var file in lista)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))
                return BadRequest(new { detail = "Formato inválido (aceite JPG, PNG ou WEBP)." });

            byte[] bytes;
            using (var ms = new MemoryStream())
            {
                await file.CopyToAsync(ms, ct);
                bytes = ms.ToArray();
            }

            var hashHex = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();
            if (t.Fotos.Any(f => f.HashConteudo.Equals(hashHex, StringComparison.OrdinalIgnoreCase)))
                return Conflict(new { detail = "Esta foto já existe neste tipo de quarto" });

            var fileName = $"{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}_{Guid.NewGuid().ToString("N")[..6]}{ext}";
            await System.IO.File.WriteAllBytesAsync(Path.Combine(dir, fileName), bytes, ct);

            var url = $"/uploads/suites/{id_tipo}/{fileName}";
            var principal = t.Fotos.Count == 0 && adicionadas.Count == 0;
            maxOrdem++;

            var foto = new TipoQuartoFoto
            {
                IdTipo = id_tipo,
                Caminho = url,
                LegendaPt = string.IsNullOrWhiteSpace(legenda_pt) ? $"{t.Designacao} — foto {maxOrdem}" : legenda_pt.Trim(),
                LegendaEn = string.IsNullOrWhiteSpace(legenda_en) ? $"{t.Designacao} — photo {maxOrdem}" : legenda_en.Trim(),
                Categoria = cat,
                Ordem = maxOrdem,
                Principal = principal,
                HashConteudo = hashHex
            };
            _db.TipoQuartoFotos.Add(foto);
            t.Fotos.Add(foto);
            if (principal) t.Imagem = url;
        }

        var gal = t.Fotos.OrderByDescending(f => f.Principal).ThenBy(f => f.Ordem).Select(f => f.Caminho).ToList();
        t.GaleriaJson = System.Text.Json.JsonSerializer.Serialize(gal);
        await _db.SaveChangesAsync(ct);

        adicionadas = t.Fotos
            .OrderByDescending(f => f.Principal).ThenBy(f => f.Ordem)
            .Select(f => new TipoQuartoFotoDto(f.IdFoto, f.IdTipo, f.Caminho, f.LegendaPt, f.LegendaEn, f.Categoria, f.Ordem, f.Principal, f.HashConteudo))
            .ToList();

        return Ok(new { galeria = gal, fotos = adicionadas });
    }

    [Authorize(Roles = "gestor,administrador")]
    [HttpPatch("tipos-quarto/{id_tipo:int}/fotos/reordenar")]
    public async Task<IActionResult> ReordenarFotosTipo(int id_tipo, [FromBody] ReordenarFotosDto dto, CancellationToken ct)
    {
        var fotos = await _db.TipoQuartoFotos.Where(f => f.IdTipo == id_tipo).ToListAsync(ct);
        for (var i = 0; i < dto.ids_ordenados.Count; i++)
        {
            var f = fotos.FirstOrDefault(x => x.IdFoto == dto.ids_ordenados[i]);
            if (f is not null) f.Ordem = i + 1;
        }
        await _db.SaveChangesAsync(ct);
        return Ok(new { mensagem = "Ordem actualizada." });
    }

    [Authorize(Roles = "gestor,administrador")]
    [HttpPatch("tipos-quarto/{id_tipo:int}/fotos/{id_foto:int}/principal")]
    public async Task<IActionResult> DefinirFotoPrincipal(int id_tipo, int id_foto, CancellationToken ct)
    {
        var t = await _db.TiposQuarto.Include(x => x.Fotos).FirstOrDefaultAsync(x => x.IdTipo == id_tipo, ct);
        if (t is null) return NotFound(new { detail = "Tipo de suíte não encontrado." });
        var alvo = t.Fotos.FirstOrDefault(f => f.IdFoto == id_foto);
        if (alvo is null) return NotFound(new { detail = "Foto não encontrada." });

        foreach (var f in t.Fotos)
            f.Principal = f.IdFoto == id_foto;
        t.Imagem = alvo.Caminho;
        await _db.SaveChangesAsync(ct);
        return Ok(new { mensagem = "Foto principal actualizada.", imagem = t.Imagem });
    }

    [Authorize(Roles = "gestor,administrador")]
    [HttpDelete("tipos-quarto/{id_tipo:int}/fotos/{id_foto:int}")]
    public async Task<IActionResult> RemoverFotoTipo(int id_tipo, int id_foto, CancellationToken ct)
    {
        var t = await _db.TiposQuarto.Include(x => x.Fotos).FirstOrDefaultAsync(x => x.IdTipo == id_tipo, ct);
        if (t is null) return NotFound(new { detail = "Tipo de suíte não encontrado." });
        var alvo = t.Fotos.FirstOrDefault(f => f.IdFoto == id_foto);
        if (alvo is null) return NotFound(new { detail = "Foto não encontrada." });

        _db.TipoQuartoFotos.Remove(alvo);
        t.Fotos.Remove(alvo);
        if (alvo.Principal && t.Fotos.Count > 0)
        {
            var primeira = t.Fotos.OrderBy(f => f.Ordem).First();
            primeira.Principal = true;
            t.Imagem = primeira.Caminho;
        }
        t.GaleriaJson = System.Text.Json.JsonSerializer.Serialize(t.Fotos.OrderByDescending(f => f.Principal).ThenBy(f => f.Ordem).Select(f => f.Caminho));
        await _db.SaveChangesAsync(ct);
        return Ok(new { mensagem = "Foto removida." });
    }

    [Authorize(Roles = "gestor,administrador")]
    [HttpPut("tarifas/{id_tarifa:int}")]
    public async Task<IActionResult> ActualizarTarifa(int id_tarifa, [FromBody] TarifaUpdateDto dto, CancellationToken ct)
    {
        var t = await _db.Tarifas.FirstOrDefaultAsync(x => x.IdTarifa == id_tarifa, ct);
        if (t is null) return NotFound(new { detail = "Tarifa não encontrada." });
        if (dto.preco_noite.HasValue) t.PrecoNoite = dto.preco_noite.Value;
        if (dto.data_inicio.HasValue) t.DataInicio = dto.data_inicio.Value;
        if (dto.data_fim.HasValue) t.DataFim = dto.data_fim.Value;
        if (dto.epoca is not null) t.Epoca = dto.epoca;
        if (t.DataFim < t.DataInicio) return BadRequest(new { detail = "A data de fim deve ser igual ou posterior à data de início." });
        await _db.SaveChangesAsync(ct);
        return Ok(new TarifaOutDto(t.IdTarifa, t.IdTipo, t.PrecoNoite, t.DataInicio, t.DataFim, t.Epoca));
    }

    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("quartos")]
    public async Task<IActionResult> ListarQuartos([FromQuery] int? andar, [FromQuery] string? estado, [FromQuery] int? id_tipo, CancellationToken ct)
    {
        var q = _db.Quartos.Include(x => x.TipoQuarto).AsNoTracking().Where(x => x.Activo);
        if (andar.HasValue) q = q.Where(x => x.Andar == andar.Value);
        if (!string.IsNullOrWhiteSpace(estado)) q = q.Where(x => x.Estado == estado);
        if (id_tipo.HasValue) q = q.Where(x => x.IdTipo == id_tipo.Value);
        var list = await q.OrderBy(x => x.Andar).ThenBy(x => x.Numero).ToListAsync(ct);
        return Ok(list.Select(x => new
        {
            id_quarto = x.IdQuarto,
            numero = x.Numero,
            andar = x.Andar,
            id_tipo = x.IdTipo,
            estado = x.Estado,
            tipo_designacao = x.TipoQuarto.Designacao,
            capacidade = x.TipoQuarto.Capacidade,
            max_hospedes = x.TipoQuarto.MaxHospedes,
            area_m2 = x.TipoQuarto.AreaM2,
            n_quartos_dormir = x.TipoQuarto.NQuartosDormir,
            n_casas_banho = x.TipoQuarto.NCasasBanho,
            camas_resumo = TipoQuartoHelper.FormatarCamasResumo(x.TipoQuarto, false),
            vista = x.TipoQuarto.Vista,
            entrada_privativa = x.TipoQuarto.EntradaPrivativa,
            bloqueado_ate = x.BloqueadoAte,
            motivo_bloqueio = x.MotivoBloqueio,
            activo = x.Activo
        }));
    }

    [Authorize(Roles = "recepcionista,gestor")]
    [HttpPatch("quartos/{id_quarto:int}/estado")]
    public async Task<IActionResult> MudarEstadoQuarto(int id_quarto, [FromBody] QuartoEstadoPatchDto dto, CancellationToken ct)
        => Ok(await _svc.AlterarEstadoQuartoAsync(id_quarto, dto.estado, origemM3: false, IdUtilizador, ct));

    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("disponibilidade")]
    public async Task<IActionResult> ConsultarDisponibilidade([FromQuery] DateOnly data_entrada, [FromQuery] DateOnly data_saida, [FromQuery] int n_hospedes = 1, [FromQuery] int? id_tipo = null, CancellationToken ct = default)
    {
        var quartos = await _disp.ListarQuartosDisponiveisAsync(data_entrada, data_saida, n_hospedes, id_tipo, ct);
        var res = new List<object>();
        foreach (var q in quartos)
        {
            var det = await _preco.CalcularPrecoDetalhadoAsync(q.IdTipo, data_entrada, data_saida, ct: ct);
            res.Add(new
            {
                id_quarto = q.IdQuarto,
                numero = q.Numero,
                andar = q.Andar,
                id_tipo = q.IdTipo,
                tipo_designacao = q.TipoQuarto.Designacao,
                capacidade = q.TipoQuarto.Capacidade,
                estado = q.Estado,
                valor_estimado = det.subtotal_alojamento
            });
        }
        return Ok(res);
    }

    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("calcular-preco")]
    public async Task<IActionResult> CalcularPreco([FromQuery] int id_tipo, [FromQuery] DateOnly data_entrada, [FromQuery] DateOnly data_saida, [FromQuery] int desconto_percentagem = 0, [FromQuery] bool cama_extra = false, CancellationToken ct = default)
        => Ok(await _preco.CalcularPrecoDetalhadoAsync(id_tipo, data_entrada, data_saida, desconto_percentagem, cama_extra ? 1 : 0, ct));

    // RESERVAS
    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("reservas")]
    public async Task<IActionResult> ListarReservas([FromQuery] string? q, [FromQuery] string? estado, [FromQuery] int page = 1, [FromQuery] int page_size = 10, CancellationToken ct = default)
    {
        var query = _db.Reservas.Include(r => r.Cliente).Include(r => r.Quarto).ThenInclude(qt => qt.TipoQuarto).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim().ToLower();
            query = query.Where(r => r.Codigo.ToLower().Contains(t) || r.Cliente.Nome.ToLower().Contains(t) || r.Cliente.BiPassaporte.ToLower().Contains(t));
        }
        if (!string.IsNullOrWhiteSpace(estado))
            query = query.Where(r => r.Estado == estado);

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(r => r.IdReserva).Skip((page - 1) * page_size).Take(page_size).ToListAsync(ct);
        return Ok(new PaginatedResponseDto<ReservaOutDto>(items.Select(r => MapReserva(r, true)).ToList(), total, page, page_size));
    }

    [Authorize(Roles = "recepcionista,gestor")]
    [HttpPost("reservas")]
    public async Task<IActionResult> CriarReserva([FromBody] ReservaCreateDto dto, [FromHeader(Name = "Idempotency-Key")] string? idemKey, CancellationToken ct)
    {
        var val = await _reservaValidator.ValidateAsync(dto, ct);
        if (!val.IsValid) return BadRequest(new { detail = val.Errors[0].ErrorMessage });

        var r = await _svc.CriarReservaAsync(dto, IdFuncionario, Perfil, IdUtilizador, idemKey, Ip, ct: ct);
        return StatusCode(201, MapReserva(r));
    }

    [Authorize(Roles = "recepcionista,gestor")]
    [HttpPut("reservas/{id_reserva:int}")]
    public async Task<IActionResult> AlterarReserva(int id_reserva, [FromBody] ReservaUpdateDto dto, CancellationToken ct)
    {
        var r = await _db.Reservas.Include(x => x.Cliente).Include(x => x.Quarto).ThenInclude(q => q.TipoQuarto)
            .FirstOrDefaultAsync(x => x.IdReserva == id_reserva, ct);
        if (r is null) return NotFound(new { detail = "Reserva não encontrada." });
        if (r.Estado is not ("pendente" or "confirmada"))
            return BadRequest(new { detail = $"Reservas no estado '{r.Estado}' não podem ser alteradas." });

        var novoQId = dto.id_quarto ?? r.IdQuarto;
        var novaEnt = dto.data_entrada ?? r.DataEntrada;
        var novaSai = dto.data_saida ?? r.DataSaida;
        var novosHosp = dto.n_hospedes ?? r.NHospedes;
        if (novaSai <= novaEnt) return BadRequest(new { detail = "A data de saída deve ser posterior à data de entrada." });

        var quarto = await _db.Quartos.Include(q => q.TipoQuarto).FirstOrDefaultAsync(q => q.IdQuarto == novoQId, ct);
        if (quarto is null) return NotFound(new { detail = "Quarto não encontrado." });
        if (novosHosp > quarto.TipoQuarto.Capacidade) return BadRequest(new { detail = "Número de hóspedes excede a capacidade do quarto." });
        if (await _disp.VerificarSobreposicaoAsync(novoQId, novaEnt, novaSai, id_reserva, ct))
            return Conflict(new { detail = "Existe conflito de datas para o quarto seleccionado." });

        r.IdQuarto = novoQId;
        r.DataEntrada = novaEnt;
        r.DataSaida = novaSai;
        r.NHospedes = novosHosp;
        if (dto.pedidos_especiais is not null) r.PedidosEspeciais = dto.pedidos_especiais;
        var det = await _preco.CalcularPrecoDetalhadoAsync(quarto.IdTipo, novaEnt, novaSai, ct: ct);
        r.ValorTotal = det.total;
        r.RotuloVersao++;
        r.IdFuncionario = IdFuncionario;
        await _db.SaveChangesAsync(ct);
        r.Quarto = quarto;
        return Ok(MapReserva(r));
    }

    [Authorize(Roles = "recepcionista,gestor")]
    [HttpPost("reservas/{id_reserva:int}/confirmar")]
    public async Task<IActionResult> ConfirmarReserva(int id_reserva, CancellationToken ct)
        => Ok(MapReserva(await _svc.ConfirmarReservaAsync(id_reserva, IdFuncionario, IdUtilizador, Ip, ct)));

    [Authorize(Roles = "recepcionista,gestor")]
    [HttpPost("reservas/{id_reserva:int}/cancelar")]
    public async Task<IActionResult> CancelarReserva(int id_reserva, [FromBody] ReservaCancelarDto? dto, CancellationToken ct)
    {
        var (r, retido, tardio, msg) = await _svc.CancelarReservaAsync(id_reserva, IdFuncionario, motivo: dto?.motivo, idUtilizador: IdUtilizador, ip: Ip, ct: ct);
        return Ok(new { reserva = MapReserva(r), sinal_retido = retido, menos_de_24h = tardio, mensagem = msg });
    }

    [Authorize(Roles = "gestor")]
    [HttpPost("reservas/{id_reserva:int}/reabrir")]
    public async Task<IActionResult> ReabrirReserva(int id_reserva, [FromBody] ReservaReabrirDto dto, CancellationToken ct)
        => Ok(MapReserva(await _svc.ReabrirReservaAsync(id_reserva, dto.motivo, IdFuncionario, IdUtilizador, Ip, ct)));

    [Authorize(Roles = "recepcionista,gestor")]
    [HttpPost("reservas/{id_reserva:int}/no-show")]
    public async Task<IActionResult> MarcarNoShow(int id_reserva, CancellationToken ct)
        => Ok(MapReserva(await _svc.MarcarNoShowAsync(id_reserva, IdFuncionario, IdUtilizador, ip: Ip, ct: ct)));

    // RÓTULO & SCANNER (Secção 12)
    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("reservas/{id_reserva:int}/rotulo")]
    public async Task<IActionResult> ObterRotuloHtml(int id_reserva, [FromQuery] string? lang, [FromQuery] string formato = "a5", CancellationToken ct = default)
    {
        var r = await _db.Reservas.Include(x => x.Cliente).Include(x => x.Quarto).ThenInclude(q => q.TipoQuarto)
            .FirstOrDefaultAsync(x => x.IdReserva == id_reserva, ct);
        if (r is null) return NotFound(new { detail = "Reserva não encontrada." });
        var html = await _voucher.RenderizarHtmlAsync(r, lang ?? r.Idioma, formato, ct);
        _audit.Registar(IdUtilizador, "rotulo.emitido", "reserva", id_reserva, depois: new { r.RotuloVersao, formato }, ip: Ip);
        await _db.SaveChangesAsync(ct);
        return Content(html, "text/html", Encoding.UTF8);
    }

    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("reservas/{id_reserva:int}/rotulo.pdf")]
    public async Task<IActionResult> ObterRotuloPdf(int id_reserva, [FromQuery] string? lang, [FromQuery] string formato = "a5", CancellationToken ct = default)
    {
        var r = await _db.Reservas.Include(x => x.Cliente).Include(x => x.Quarto).ThenInclude(q => q.TipoQuarto)
            .FirstOrDefaultAsync(x => x.IdReserva == id_reserva, ct);
        if (r is null) return NotFound(new { detail = "Reserva não encontrada." });
        var pdf = await _voucher.RenderizarPdfAsync(r, lang ?? r.Idioma, formato, ct);
        return File(pdf, "application/pdf", $"rotulo_{r.Codigo}.pdf");
    }

    [Authorize(Roles = "recepcionista,gestor")]
    [HttpPost("reservas/{id_reserva:int}/rotulo/enviar-email")]
    public async Task<IActionResult> EnviarRotuloEmail(int id_reserva, [FromQuery] string? lang, CancellationToken ct = default)
    {
        var r = await _db.Reservas.Include(x => x.Cliente).FirstOrDefaultAsync(x => x.IdReserva == id_reserva, ct);
        if (r is null) return NotFound(new { detail = "Reserva não encontrada." });
        await _notif.EnviarAsync("confirmacao_reserva", r.Cliente.Email, lang ?? r.Idioma,
            new() { ["codigo"] = r.Codigo, ["entrada"] = r.DataEntrada.ToString("yyyy-MM-dd"), ["saida"] = r.DataSaida.ToString("yyyy-MM-dd") }, ct);
        return Ok(new { mensagem = $"Rótulo enviado para {r.Cliente.Email}." });
    }

    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("verificar-codigo")]
    public async Task<IActionResult> VerificarCodigo([FromQuery] string codigo, [FromQuery] string? t, CancellationToken ct)
    {
        var cod = codigo.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(t) && !_voucher.VerificarTokenQr(cod, t))
            return BadRequest(new { detail = "QR Code adulterado ou assinatura HMAC inválida." });

        var r = await _db.Reservas.Include(x => x.Cliente).Include(x => x.Quarto).ThenInclude(q => q.TipoQuarto)
            .FirstOrDefaultAsync(x => x.Codigo == cod, ct);
        if (r is null) return NotFound(new { detail = "Código de reserva não encontrado." });

        var totalPago = await _db.Pagamentos
            .Where(p => p.IdReserva == r.IdReserva && p.Estado == "confirmado" && (p.Tipo == "sinal" || p.Tipo == "final"))
            .SumAsync(p => (decimal?)p.Valor, ct) ?? 0m;

        string? aviso = r.Estado switch
        {
            "cancelada" => "Reserva CANCELADA. Não permite check-in.",
            "no_show" => "Reserva marcada como NO-SHOW.",
            "concluida" => "Estadia já concluída (código já utilizado).",
            "em_curso" => "Hóspede já se encontra em estadia.",
            "pendente" when r.ExpiraEm.HasValue && r.ExpiraEm.Value <= DateTime.UtcNow => "Reserva pendente com prazo de sinal EXPIRADO.",
            _ => null
        };

        return Ok(new
        {
            reserva = MapReserva(r),
            total_pago = totalPago,
            saldo_divida = Math.Max(0, r.ValorTotal - totalPago),
            aviso,
            qr_url = _voucher.ConstruirUrlQr(r.Codigo)
        });
    }

    // HOSPEDAGENS: CHECK-IN E CHECK-OUT
    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("hospedagens")]
    public async Task<IActionResult> ListarHospedagens([FromQuery] string? estado, [FromQuery] int page = 1, [FromQuery] int page_size = 10, CancellationToken ct = default)
    {
        var q = _db.Hospedagens.Include(h => h.Cliente).Include(h => h.Quarto).ThenInclude(qt => qt.TipoQuarto).Include(h => h.Reserva).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(estado)) q = q.Where(h => h.Estado == estado);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(h => h.IdHospedagem).Skip((page - 1) * page_size).Take(page_size).ToListAsync(ct);
        return Ok(new
        {
            items = items.Select(h => new
            {
                id_hospedagem = h.IdHospedagem,
                id_reserva = h.IdReserva,
                reserva_codigo = h.Reserva?.Codigo,
                id_cliente = h.IdCliente,
                cliente_nome = h.Cliente.Nome,
                id_quarto = h.IdQuarto,
                quarto_numero = h.Quarto.Numero,
                tipo_designacao = h.Quarto.TipoQuarto.Designacao,
                data_checkin = h.DataCheckin,
                data_checkout = h.DataCheckout,
                estado = h.Estado,
                id_funcionario = h.IdFuncionario,
                caucao_valor = h.CaucaoValor,
                conta_em_aberto = h.ContaEmAberto
            }).ToList(),
            total,
            page,
            page_size
        });
    }

    [Authorize(Roles = "recepcionista,gestor")]
    [HttpPost("hospedagens/checkin")]
    public async Task<IActionResult> Checkin([FromBody] CheckinRequestDto dto, CancellationToken ct)
    {
        if (dto.aprovacao_gestor_restricao && Perfil is not ("gestor" or "administrador"))
            return StatusCode(403, new { detail = "Aprovação de cliente com restrição exige perfil de Gestor." });
        var h = await _svc.RealizarCheckinAsync(dto, IdFuncionario, IdUtilizador, ip: Ip, ct: ct);
        return StatusCode(201, new { id_hospedagem = h.IdHospedagem, id_reserva = h.IdReserva, id_quarto = h.IdQuarto, quarto_numero = h.Quarto.Numero, estado = h.Estado });
    }

    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("hospedagens/{id_hospedagem:int}/conta")]
    public async Task<IActionResult> ObterConta(int id_hospedagem, CancellationToken ct)
        => Ok(await _svc.CalcularContaAlojamentoAsync(id_hospedagem, ct));

    [Authorize(Roles = "recepcionista,gestor")]
    [HttpPost("hospedagens/{id_hospedagem:int}/checkout")]
    public async Task<IActionResult> Checkout(int id_hospedagem, [FromBody] CheckoutRequestDto dto, CancellationToken ct)
    {
        if (dto.autorizar_conta_aberta && Perfil is not ("gestor" or "administrador"))
            return StatusCode(403, new { detail = "Encerrar com conta em aberto exige autorização do Gestor." });
        var h = await _svc.RealizarCheckoutAsync(id_hospedagem, dto, IdFuncionario, IdUtilizador, ip: Ip, ct: ct);
        return Ok(new { id_hospedagem = h.IdHospedagem, quarto_numero = h.Quarto.Numero, estado = h.Estado });
    }

    // PAGAMENTOS, FECHO DE CAIXA E AUDITORIA
    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("pagamentos")]
    public async Task<IActionResult> ListarPagamentos([FromQuery] int page = 1, [FromQuery] int page_size = 10, CancellationToken ct = default)
    {
        var total = await _db.Pagamentos.CountAsync(ct);
        var items = await _db.Pagamentos.Include(p => p.Reserva).ThenInclude(r => r!.Cliente)
            .OrderByDescending(p => p.IdPagamento).Skip((page - 1) * page_size).Take(page_size).ToListAsync(ct);
        var outItems = items.Select(p => new PagamentoOutDto(
            p.IdPagamento, p.IdReserva, p.Reserva?.Codigo, p.IdHospedagem, p.Reserva?.Cliente?.Nome,
            p.Valor, p.Metodo, p.Tipo, p.Estado, p.NumeroComprovativo, p.MotivoEstorno, p.DataPagamento, p.IdFuncionario)).ToList();
        return Ok(new PaginatedResponseDto<PagamentoOutDto>(outItems, total, page, page_size));
    }

    [Authorize(Roles = "recepcionista,gestor")]
    [HttpPost("pagamentos")]
    public async Task<IActionResult> RegistarPagamento([FromBody] PagamentoCreateDto dto, CancellationToken ct)
    {
        if (!dto.id_reserva.HasValue && !dto.id_hospedagem.HasValue)
            return BadRequest(new { detail = "Indique a reserva ou a hospedagem associada ao pagamento." });

        var pag = new Pagamento
        {
            IdReserva = dto.id_reserva,
            IdHospedagem = dto.id_hospedagem,
            Valor = dto.valor,
            Metodo = dto.metodo,
            Tipo = dto.tipo,
            Estado = dto.metodo == "transferencia" ? "por_validar" : "confirmado",
            NumeroComprovativo = await _svc.GerarNumeroComprovativoAsync(DateTime.UtcNow.Year, ct),
            IdFuncionario = IdFuncionario,
        };
        _db.Pagamentos.Add(pag);
        await _db.SaveChangesAsync(ct);
        return StatusCode(201, new PagamentoOutDto(pag.IdPagamento, pag.IdReserva, null, pag.IdHospedagem, null, pag.Valor, pag.Metodo, pag.Tipo, pag.Estado, pag.NumeroComprovativo, pag.MotivoEstorno, pag.DataPagamento, pag.IdFuncionario));
    }

    [Authorize(Roles = "gestor")]
    [HttpPost("pagamentos/{id_pagamento:int}/estornar")]
    public async Task<IActionResult> EstornarPagamento(int id_pagamento, [FromBody] PagamentoEstornoDto dto, CancellationToken ct)
    {
        var p = await _svc.EstornarPagamentoAsync(id_pagamento, dto.motivo, IdFuncionario, IdUtilizador, Ip, ct);
        return Ok(new PagamentoOutDto(p.IdPagamento, p.IdReserva, null, p.IdHospedagem, null, p.Valor, p.Metodo, p.Tipo, p.Estado, p.NumeroComprovativo, p.MotivoEstorno, p.DataPagamento, p.IdFuncionario));
    }

    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("fecho-caixa")]
    public async Task<IActionResult> ListarFechosCaixa(CancellationToken ct)
    {
        var q = _db.FechosCaixa.AsNoTracking();
        if (Perfil == "recepcionista") q = q.Where(f => f.IdFuncionario == IdFuncionario);
        var list = await q.OrderByDescending(f => f.Id).ToListAsync(ct);
        return Ok(list.Select(f => new FechoCaixaOutDto(f.Id, f.IdFuncionario, f.Data, f.Turno, f.TotalNumerario, f.TotalTpa, f.TotalTransferencia, f.TotalDeclarado, f.Diferenca, f.Estado)));
    }

    [Authorize(Roles = "recepcionista,gestor")]
    [HttpPost("fecho-caixa")]
    public async Task<IActionResult> FecharCaixa([FromBody] FechoCaixaCreateDto dto, CancellationToken ct)
    {
        var f = await _svc.FecharTurnoCaixaAsync(IdFuncionario, dto.turno, dto.total_declarado, IdUtilizador, ip: Ip, ct: ct);
        return StatusCode(201, new FechoCaixaOutDto(f.Id, f.IdFuncionario, f.Data, f.Turno, f.TotalNumerario, f.TotalTpa, f.TotalTransferencia, f.TotalDeclarado, f.Diferenca, f.Estado));
    }

    [Authorize(Roles = "gestor,administrador")]
    [HttpPost("auditoria-nocturna/fecho-dia")]
    public async Task<IActionResult> FechoDiaManual([FromQuery] DateOnly? data_ref, CancellationToken ct)
        => Ok(await _nightAudit.ExecutarFechoDiaAsync(data_ref, idFuncionario: IdFuncionario, idUtilizador: IdUtilizador, ct: ct));

    [Authorize(Roles = "gestor,administrador")]
    [HttpGet("auditoria")]
    public async Task<IActionResult> ListarAuditoria([FromQuery] int limit = 50, CancellationToken ct = default)
        => Ok(await _db.LogsAuditoria.AsNoTracking().OrderByDescending(l => l.Id).Take(limit)
            .Select(l => new { id = l.Id, id_utilizador = l.IdUtilizador, accao = l.Accao, entidade = l.Entidade, id_entidade = l.IdEntidade, antes_json = l.AntesJson, depois_json = l.DepoisJson, data_hora = l.DataHora, ip = l.Ip })
            .ToListAsync(ct));

    // RELATÓRIOS + CSV
    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("relatorios/ocupacao")]
    public async Task<IActionResult> RelatorioOcupacao([FromQuery] DateOnly data_inicio, [FromQuery] DateOnly data_fim, [FromQuery] int? id_tipo, CancellationToken ct)
    {
        if (data_fim < data_inicio) return BadRequest(new { detail = "A data de fim deve ser igual ou posterior à data de início." });
        var qQuartos = _db.Quartos.Where(q => q.Activo);
        if (id_tipo.HasValue) qQuartos = qQuartos.Where(q => q.IdTipo == id_tipo.Value);
        var totalQuartos = await qQuartos.CountAsync(ct);

        var dias = new List<object>();
        decimal somaReceita = 0;
        var somaOcupados = 0;
        var taxas = new List<double>();

        for (var dia = data_inicio; dia <= data_fim; dia = dia.AddDays(1))
        {
            var resDia = await _db.Reservas.Include(r => r.Quarto)
                .Where(r => (r.Estado == "confirmada" || r.Estado == "em_curso" || r.Estado == "concluida") && r.DataEntrada <= dia && r.DataSaida > dia && (!id_tipo.HasValue || r.Quarto.IdTipo == id_tipo.Value))
                .ToListAsync(ct);

            var ocupados = resDia.Select(r => r.IdQuarto).Distinct().Count();
            var recDia = resDia.Sum(r => Math.Round(r.ValorTotal / Math.Max(1, r.DataSaida.DayNumber - r.DataEntrada.DayNumber), 0));
            somaReceita += recDia;
            somaOcupados += ocupados;
            var taxa = totalQuartos > 0 ? Math.Round(ocupados * 100.0 / totalQuartos, 1) : 0.0;
            taxas.Add(taxa);
            dias.Add(new { data = dia.ToString("yyyy-MM-dd"), quartos_ocupados = ocupados, total_quartos = totalQuartos, taxa_ocupacao = taxa, receita_estimada = recDia });
        }

        var nDias = Math.Max(1, dias.Count);
        var adr = somaOcupados > 0 ? Math.Round(somaReceita / somaOcupados, 0) : 0m;
        var revpar = totalQuartos > 0 ? Math.Round(somaReceita / (totalQuartos * nDias), 0) : 0m;

        var porOrigem = await _db.Reservas.GroupBy(r => r.Origem).Select(g => new { k = g.Key, v = g.Count() }).ToDictionaryAsync(x => x.k, x => x.v, ct);
        var porMetodo = await _db.Pagamentos.Where(p => p.Estado == "confirmado").GroupBy(p => p.Metodo).Select(g => new { k = g.Key, v = g.Sum(x => (long)x.Valor) }).ToDictionaryAsync(x => x.k, x => x.v, ct);

        return Ok(new
        {
            data_inicio,
            data_fim,
            media_taxa = Math.Round(taxas.Average(), 1),
            adr,
            revpar,
            receita_total_estimada = somaReceita,
            reservas_por_origem = porOrigem,
            receita_por_metodo = porMetodo,
            dias
        });
    }

    [Authorize(Roles = "recepcionista,gestor,administrador")]
    [HttpGet("relatorios/reservas.csv")]
    public async Task<IActionResult> ExportarCsv([FromQuery] DateOnly? data_inicio, [FromQuery] DateOnly? data_fim, CancellationToken ct)
    {
        var q = _db.Reservas.Include(r => r.Cliente).Include(r => r.Quarto).AsNoTracking();
        if (data_inicio.HasValue) q = q.Where(r => r.DataEntrada >= data_inicio.Value);
        if (data_fim.HasValue) q = q.Where(r => r.DataEntrada <= data_fim.Value);
        var list = await q.OrderByDescending(r => r.DataEntrada).ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("Código;Cliente;Origem;Quarto;Entrada;Saída;Hóspedes;Estado;Total (Kz)");
        foreach (var r in list)
            sb.AppendLine($"{r.Codigo};{r.Cliente.Nome};{r.Origem};{r.Quarto.Numero};{r.DataEntrada:yyyy-MM-dd};{r.DataSaida:yyyy-MM-dd};{r.NHospedes};{r.Estado};{r.ValorTotal}");

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv; charset=utf-8", "reservas_hotelgest.csv");
    }
}
