namespace HotelGest.Core.Contracts;

public sealed record QuartoIntegracaoDto(
    int id_quarto,
    string numero,
    int andar,
    int id_tipo,
    string estado,
    string? tipo_designacao,
    int? capacidade);

public sealed record HospedagemIntegracaoDto(
    int id_hospedagem,
    int? id_reserva,
    string? reserva_codigo,
    int id_cliente,
    string? cliente_nome,
    int id_quarto,
    string? quarto_numero,
    string? tipo_designacao,
    DateTime data_checkin,
    DateTime? data_checkout,
    string estado,
    int id_funcionario);

public sealed record ConsumoItemDto(
    string descricao,
    int quantidade,
    decimal valor_unitario,
    decimal subtotal,
    string data);

public sealed record ContaHospedagemDto(
    int id_hospedagem,
    string quarto_numero,
    string cliente_nome,
    int noites,
    decimal valor_alojamento,
    decimal suplementos,
    decimal caucao_valor,
    IReadOnlyList<ConsumoItemDto> consumos,
    decimal total_consumos,
    decimal total_ja_pago,
    decimal total_geral,
    decimal saldo_a_pagar);

/// <summary>
/// Interface pública do Módulo 1 para chamadas directas no mesmo processo por M2/M3/M4 (Secção 0.6).
/// </summary>
public interface IReservasIntegracao
{
    Task<QuartoIntegracaoDto?> ObterQuartoAsync(int idQuarto, CancellationToken ct = default);
    Task<QuartoIntegracaoDto> AlterarEstadoQuartoAsync(int idQuarto, string novoEstado, bool origemM3, int? idUtilizador, CancellationToken ct = default);
    Task<HospedagemIntegracaoDto?> ObterHospedagemActivaAsync(int idQuarto, CancellationToken ct = default);
    Task<ContaHospedagemDto> CalcularContaAlojamentoAsync(int idHospedagem, CancellationToken ct = default);
}

/// <summary>
/// Adaptador de consumos do Módulo 2 (stub por omissão, activado por Integracao:M2=true).
/// </summary>
public interface IConsumosAdapter
{
    Task<IReadOnlyList<ConsumoItemDto>> ObterConsumosAsync(int idHospedagem, CancellationToken ct = default);
}
