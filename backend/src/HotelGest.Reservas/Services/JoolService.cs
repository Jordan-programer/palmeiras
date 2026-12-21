using System.Data;
using System.Text.Json;
using HotelGest.Core.Contracts;
using HotelGest.Core.Exceptions;
using HotelGest.Reservas.Data;
using HotelGest.Reservas.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelGest.Reservas.Services;

public sealed class JoolService : IJoolService
{
    private readonly ReservasDbContext _db;
    private readonly ReservasService _reservas;
    private readonly INotificationService _notif;
    private readonly AuditService _audit;

    public JoolService(
        ReservasDbContext db,
        ReservasService reservas,
        INotificationService notif,
        AuditService audit)
    {
        _db = db;
        _reservas = reservas;
        _notif = notif;
        _audit = audit;
    }

    public async Task<IReadOnlyList<JoolProdutoDto>> ListarProdutosActivosAsync(string? categoria = null, CancellationToken ct = default)
    {
        var q = _db.JoolProdutos.AsNoTracking().Where(p => p.Activo);
        if (!string.IsNullOrWhiteSpace(categoria))
            q = q.Where(p => p.Categoria == categoria.Trim().ToLowerInvariant());

        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        var list = await q
            .Where(p => p.DisponivelAte == null || p.DisponivelAte >= hoje)
            .OrderBy(p => p.Categoria)
            .ThenBy(p => p.IdProduto)
            .ToListAsync(ct);

        return list.Select(p => new JoolProdutoDto(
            p.IdProduto, p.Categoria, p.NomePt, p.NomeEn, p.DescricaoPt, p.DescricaoEn,
            p.NPecas, p.Preco, p.Imagem, p.Activo, p.DisponivelAte)).ToList();
    }

    public async Task<JoolEncomendaCriadaResult> CriarEncomendaAsync(JoolEncomendaCreateInput input, CancellationToken ct = default)
    {
        if (!input.consentimento)
            throw new DomainException(400, "É necessário aceitar o consentimento de dados.");
        if (input.itens is null || input.itens.Count == 0)
            throw new DomainException(400, "Seleccione pelo menos um produto.");

        var minData = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(48));
        if (input.data_pretendida < minData)
            throw new DomainException(400, "A data pretendida deve ter uma antecedência mínima de 48 horas.");

        if (input.tipo_entrega == "entrega" && string.IsNullOrWhiteSpace(input.morada))
            throw new DomainException(400, "Indique a morada para entrega.");

        if (!string.IsNullOrWhiteSpace(input.idempotency_key))
        {
            var existente = await _db.JoolEncomendas.AsNoTracking()
                .FirstOrDefaultAsync(e => e.IdempotencyKey == input.idempotency_key, ct);
            if (existente is not null)
                return new JoolEncomendaCriadaResult(existente.Codigo, existente.Total, "Encomenda já registada.");
        }

        var strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

            var ids = input.itens.Select(i => i.id_produto).Distinct().ToList();
            var produtos = await _db.JoolProdutos
                .Where(p => ids.Contains(p.IdProduto) && p.Activo)
                .ToDictionaryAsync(p => p.IdProduto, ct);

            if (produtos.Count != ids.Count)
                throw new DomainException(400, "Um ou mais produtos seleccionados não estão disponíveis.");

            decimal total = 0m;
            var itens = new List<JoolEncomendaItem>();
            foreach (var item in input.itens)
            {
                if (item.quantidade < 1)
                    throw new DomainException(400, "A quantidade deve ser pelo menos 1.");
                var prod = produtos[item.id_produto];
                total += prod.Preco * item.quantidade;
                itens.Add(new JoolEncomendaItem
                {
                    IdProduto = prod.IdProduto,
                    Quantidade = item.quantidade,
                    PrecoUnitario = prod.Preco
                });
            }

            var codigo = await _reservas.GerarCodigoSequencialAsync("JOOL", DateTime.UtcNow.Year, ct);
            var enc = new JoolEncomenda
            {
                Codigo = codigo,
                Nome = input.nome.Trim(),
                Telefone = input.telefone.Trim(),
                Email = input.email.Trim().ToLowerInvariant(),
                TipoEntrega = input.tipo_entrega,
                Morada = input.tipo_entrega == "entrega" ? input.morada?.Trim() : null,
                DataPretendida = input.data_pretendida,
                MensagemCartao = input.mensagem_cartao?.Trim(),
                Estado = "nova",
                Total = total,
                IdempotencyKey = input.idempotency_key,
                DataCriacao = DateTime.UtcNow,
                Itens = itens
            };

            _db.JoolEncomendas.Add(enc);
            await _db.SaveChangesAsync(ct);

            _audit.Registar(null, "jool.encomenda_criada", "jool_encomenda", enc.IdEncomenda, null,
                new { codigo = enc.Codigo, total = enc.Total });
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            await _notif.EnviarAsync("jool_encomenda_recebida", enc.Email, input.idioma, new()
            {
                ["codigo"] = enc.Codigo,
                ["total"] = $"{enc.Total:N0} Kz"
            }, ct);

            return new JoolEncomendaCriadaResult(enc.Codigo, enc.Total, "Encomenda registada com sucesso. A nossa equipa confirmará o atendimento brevemente.");
        });
    }

    public async Task<string> CriarMarcacaoBoutiqueAsync(BoutiqueMarcacaoCreateInput input, CancellationToken ct = default)
    {
        if (!input.consentimento)
            throw new DomainException(400, "É necessário aceitar o consentimento de dados.");
        if (input.n_pessoas < 1 || input.n_pessoas > 10)
            throw new DomainException(400, "O número de pessoas na boutique deve ser entre 1 e 10.");

        if (!string.IsNullOrWhiteSpace(input.idempotency_key))
        {
            var existente = await _db.BoutiqueMarcacoes.AsNoTracking()
                .FirstOrDefaultAsync(b => b.IdempotencyKey == input.idempotency_key, ct);
            if (existente is not null)
                return existente.Codigo;
        }

        var strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

            var codigo = await _reservas.GerarCodigoSequencialAsync("BTQ", DateTime.UtcNow.Year, ct);
            var marc = new BoutiqueMarcacao
            {
                Codigo = codigo,
                Nome = input.nome.Trim(),
                Telefone = input.telefone.Trim(),
                Email = input.email.Trim().ToLowerInvariant(),
                DataHora = input.data_hora,
                NPessoas = input.n_pessoas,
                Tipo = input.tipo,
                Estado = "nova",
                IdempotencyKey = input.idempotency_key,
                DataCriacao = DateTime.UtcNow
            };
            _db.BoutiqueMarcacoes.Add(marc);
            await _db.SaveChangesAsync(ct);

            _audit.Registar(null, "boutique.marcacao_criada", "boutique_marcacao", marc.IdMarcacao, null,
                new { codigo = marc.Codigo, tipo = marc.Tipo, n_pessoas = marc.NPessoas });
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            await _notif.EnviarAsync("boutique_marcacao_recebida", marc.Email, input.idioma, new()
            {
                ["codigo"] = marc.Codigo
            }, ct);

            return marc.Codigo;
        });
    }
}
