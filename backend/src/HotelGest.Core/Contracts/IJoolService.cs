namespace HotelGest.Core.Contracts;

public sealed record JoolProdutoDto(
    int id_produto,
    string categoria,
    string nome_pt,
    string nome_en,
    string descricao_pt,
    string descricao_en,
    int n_pecas,
    decimal preco,
    string imagem,
    bool activo,
    DateOnly? disponivel_ate);

public sealed record JoolEncomendaItemInput(int id_produto, int quantidade);

public sealed record JoolEncomendaCreateInput(
    string nome,
    string telefone,
    string email,
    string tipo_entrega,
    string? morada,
    DateOnly data_pretendida,
    string? mensagem_cartao,
    bool consentimento,
    List<JoolEncomendaItemInput> itens,
    string? idempotency_key = null,
    string idioma = "pt");

public sealed record JoolEncomendaCriadaResult(string codigo, decimal total, string mensagem);

public sealed record BoutiqueMarcacaoCreateInput(
    string nome,
    string telefone,
    string email,
    DateTime data_hora,
    int n_pessoas,
    string tipo,
    bool consentimento,
    string? idempotency_key = null,
    string idioma = "pt");

/// <summary>
/// Contrato do atelier Jool Chocolate (preparado para futura passagem ao M2).
/// </summary>
public interface IJoolService
{
    Task<IReadOnlyList<JoolProdutoDto>> ListarProdutosActivosAsync(string? categoria = null, CancellationToken ct = default);
    Task<JoolEncomendaCriadaResult> CriarEncomendaAsync(JoolEncomendaCreateInput input, CancellationToken ct = default);
    Task<string> CriarMarcacaoBoutiqueAsync(BoutiqueMarcacaoCreateInput input, CancellationToken ct = default);
}
