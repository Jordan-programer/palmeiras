namespace HotelGest.Reservas.Dtos;

public sealed record ConfiguracaoDto(string chave, string valor, string descricao, string tipo);
public sealed record ConfiguracaoUpdateDto(string valor);

public sealed record ClienteCreateDto(
    string nome,
    string? tipo_documento,
    string bi_passaporte,
    string nacionalidade,
    DateOnly? data_nascimento,
    string telefone,
    string? email,
    string? cidade_residencia,
    string? pais_residencia,
    string? empresa,
    string? nif);

public sealed record ClienteUpdateDto(
    string? nome,
    string? nacionalidade,
    string? telefone,
    string? email);

public sealed record ClienteOutDto(
    int id_cliente,
    string nome,
    string tipo_documento,
    string bi_passaporte,
    string nacionalidade,
    DateOnly? data_nascimento,
    string telefone,
    string email,
    DateTime data_registo,
    bool activo);

public sealed record RestricaoCreateDto(string motivo);

public sealed record TarifaCreateDto(int id_tipo, decimal preco_noite, DateOnly data_inicio, DateOnly data_fim, string epoca);
public sealed record TarifaUpdateDto(decimal? preco_noite, DateOnly? data_inicio, DateOnly? data_fim, string? epoca);
public sealed record TarifaOutDto(int id_tarifa, int id_tipo, decimal preco_noite, DateOnly data_inicio, DateOnly data_fim, string epoca);

public sealed record ComodidadeDto(int id_comodidade, string codigo, string nome_pt, string nome_en, string categoria);

public sealed record TipoQuartoFotoDto(
    int id_foto,
    int id_tipo,
    string caminho,
    string legenda_pt,
    string legenda_en,
    string categoria,
    int ordem,
    bool principal,
    string hash_conteudo);

public sealed record ReordenarFotosDto(List<int> ids_ordenados);

public sealed record TipoQuartoCreateDto(
    string designacao,
    string descricao,
    int capacidade,
    int? max_hospedes,
    decimal area_m2,
    int n_quartos_dormir,
    int n_casas_banho,
    string camas_json,
    int camas_sofa,
    string vista,
    bool entrada_privativa,
    bool varanda,
    bool jacuzzi,
    bool acesso_lounge_executivo,
    bool sala_estar,
    bool sala_jantar,
    bool kitchenette,
    string comodidades,
    List<string>? comodidades_codigos,
    string imagem,
    List<string>? galeria);

public sealed record TipoQuartoUpdateDto(
    string? designacao,
    string? descricao,
    int? capacidade,
    int? max_hospedes,
    decimal? area_m2,
    int? n_quartos_dormir,
    int? n_casas_banho,
    string? camas_json,
    int? camas_sofa,
    string? vista,
    bool? entrada_privativa,
    bool? varanda,
    bool? jacuzzi,
    bool? acesso_lounge_executivo,
    bool? sala_estar,
    bool? sala_jantar,
    bool? kitchenette,
    string? comodidades,
    List<string>? comodidades_codigos,
    string? imagem,
    List<string>? galeria);

public sealed record TipoQuartoOutDto(
    int id_tipo,
    string designacao,
    string descricao,
    int capacidade,
    int max_hospedes,
    decimal area_m2,
    int n_quartos_dormir,
    int n_casas_banho,
    string camas_json,
    string camas_resumo,
    int camas_sofa,
    string vista,
    bool entrada_privativa,
    bool varanda,
    bool jacuzzi,
    bool acesso_lounge_executivo,
    bool sala_estar,
    bool sala_jantar,
    bool kitchenette,
    string comodidades,
    IReadOnlyList<string> comodidades_codigos,
    string imagem,
    IReadOnlyList<string> galeria,
    IReadOnlyList<TipoQuartoFotoDto> fotos,
    bool activo,
    IReadOnlyList<TarifaOutDto> tarifas);

public sealed record QuartoCreateDto(string numero, int andar, int id_tipo, string estado = "livre");
public sealed record QuartoUpdateDto(string? numero, int? andar, int? id_tipo, string? estado, DateOnly? bloqueado_ate, string? motivo_bloqueio);
public sealed record QuartoEstadoPatchDto(string estado);
public sealed record QuartoBloqueioPatchDto(DateOnly? bloqueado_ate, string? motivo_bloqueio);

public sealed record PreferenciasDto(
    bool cama_extra = false,
    bool berco = false,
    string andar = "indiferente",
    bool nao_fumador = true);

public sealed record ReservaCreateDto(
    int id_cliente,
    int? id_quarto,
    int? id_tipo,
    DateOnly data_entrada,
    DateOnly data_saida,
    int? n_hospedes,
    int n_adultos = 1,
    int n_criancas = 0,
    List<int>? criancas_idades = null,
    string estado = "confirmada",
    string origem = "recepcao",
    string? pedidos_especiais = null,
    int desconto_percentagem = 0,
    string? desconto_motivo = null,
    string? hora_chegada_prevista = null,
    PreferenciasDto? preferencias = null,
    bool transfer_aeroporto = false,
    string? voo_numero = null,
    DateTime? voo_hora_chegada = null,
    bool aceite_politica = true,
    bool aceite_dados = true,
    string? metodo_sinal = null,
    decimal sinal_imediato = 0,
    string? observacoes_internas = null);

public sealed record ReservaUpdateDto(
    int? id_quarto,
    DateOnly? data_entrada,
    DateOnly? data_saida,
    int? n_hospedes,
    string? pedidos_especiais);

public sealed record ReservaCancelarDto(string? motivo);
public sealed record ReservaReabrirDto(string motivo);

public sealed record ReservaOutDto(
    int id_reserva,
    string codigo,
    int id_cliente,
    string? cliente_nome,
    string? cliente_bi,
    int id_quarto,
    string? quarto_numero,
    string? tipo_designacao,
    DateOnly data_entrada,
    DateOnly data_saida,
    int n_hospedes,
    int n_adultos,
    int n_criancas,
    string estado,
    decimal valor_total,
    DateTime data_criacao,
    int? id_funcionario,
    string origem,
    string? pedidos_especiais,
    int desconto_percentagem,
    string? desconto_motivo,
    bool desconto_aprovado,
    DateTime? expira_em,
    string? metodo_sinal,
    bool transfer_aeroporto,
    string? voo_numero);

public sealed record AcompanhanteInDto(string nome, string? bi_passaporte, DateOnly? data_nascimento, string? parentesco);

public sealed record CheckinRequestDto(
    int? id_reserva,
    int? id_cliente,
    int? id_quarto,
    DateOnly? data_saida_prevista,
    int? n_hospedes,
    List<AcompanhanteInDto>? acompanhantes,
    decimal caucao_valor = 0,
    string? caucao_metodo = null,
    string? observacoes = null,
    bool aplicar_taxa_antecipada = false,
    bool aprovacao_gestor_restricao = false);

public sealed record MudancaQuartoDto(int novo_id_quarto, string? motivo, bool ajustar_preco_upgrade = false);
public sealed record ExtensaoEstadiaDto(DateOnly nova_data_saida);

public sealed record CheckoutRequestDto(
    string metodo_pagamento = "tpa",
    decimal? valor_pago = null,
    bool aplicar_taxa_tardia = false,
    bool autorizar_conta_aberta = false,
    string? motivo_conta_aberta = null);

public sealed record PagamentoCreateDto(int? id_reserva, int? id_hospedagem, decimal valor, string metodo, string tipo);
public sealed record PagamentoEstornoDto(string motivo);

public sealed record PagamentoOutDto(
    int id_pagamento,
    int? id_reserva,
    string? reserva_codigo,
    int? id_hospedagem,
    string? cliente_nome,
    decimal valor,
    string metodo,
    string tipo,
    string estado,
    string? numero_comprovativo,
    string? motivo_estorno,
    DateTime data_pagamento,
    int id_funcionario);

public sealed record FechoCaixaCreateDto(string turno, decimal total_declarado);
public sealed record FechoCaixaOutDto(
    int id,
    int id_funcionario,
    DateOnly data,
    string turno,
    decimal total_numerario,
    decimal total_tpa,
    decimal total_transferencia,
    decimal total_declarado,
    decimal diferenca,
    string estado);

public sealed record PaginatedResponseDto<T>(IReadOnlyList<T> items, int total, int page, int page_size);
