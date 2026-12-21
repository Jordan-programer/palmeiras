using HotelGest.Reservas.Dtos;

namespace HotelGest.Public.Dtos;

public sealed record PublicReservaCreateDto(
    int id_tipo,
    DateOnly data_entrada,
    DateOnly data_saida,
    int n_adultos,
    int n_criancas,
    List<int>? criancas_idades,
    string? hora_chegada_prevista,
    PreferenciasDto? preferencias,
    bool transfer_aeroporto,
    string? voo_numero,
    DateTime? voo_hora_chegada,
    string? pedidos_especiais,
    string nome,
    string tipo_documento,
    string bi_passaporte,
    string nacionalidade,
    DateOnly data_nascimento,
    string telefone,
    string email,
    string? cidade_residencia,
    string? pais_residencia,
    string? empresa,
    string? nif,
    bool aceite_politica,
    bool aceite_dados,
    string metodo_sinal,
    string idioma = "pt",
    string? website = null);

public sealed record PublicReservaOutDto(
    int id_reserva,
    string codigo,
    string estado,
    string tipo_designacao,
    string? quarto_numero,
    DateOnly data_entrada,
    DateOnly data_saida,
    int noites,
    int n_hospedes,
    int n_adultos,
    int n_criancas,
    decimal valor_total,
    decimal valor_sinal,
    DateTime? expira_em,
    string cliente_nome,
    DateTime data_criacao,
    string qr_url,
    string idioma);

public sealed record PublicQrVerificarOutDto(
    bool valido,
    string codigo,
    string estado,
    string titular_mascarado,
    string tipo_quarto,
    DateOnly data_entrada,
    DateOnly data_saida);

public sealed record NewsletterCreateDto(string email, bool consentimento);

public sealed record ContactoCreateDto(string nome, string email, string assunto, string mensagem);

public sealed record PublicJoolEncomendaDto(
    string nome,
    string telefone,
    string email,
    string tipo_entrega,
    string? morada,
    DateOnly data_pretendida,
    string? mensagem_cartao,
    bool consentimento,
    List<HotelGest.Core.Contracts.JoolEncomendaItemInput> itens,
    string idioma = "pt",
    string? website = null);

public sealed record PublicBoutiqueMarcacaoDto(
    string nome,
    string telefone,
    string email,
    DateTime data_hora,
    int n_pessoas,
    string tipo,
    bool consentimento,
    string idioma = "pt",
    string? website = null);

public sealed record PublicViagemPedidoDto(
    string nome,
    string telefone,
    string email,
    List<string> servicos,
    string destino,
    DateOnly? data_partida,
    DateOnly? data_regresso,
    int n_viajantes,
    string? orcamento_aproximado,
    string? mensagem,
    bool consentimento,
    string idioma = "pt",
    string? website = null);

public sealed record PublicEventoPedidoDto(
    string nome,
    string? empresa,
    string telefone,
    string email,
    string tipo_evento,
    int? id_sala,
    string formato,
    DateOnly data_evento,
    TimeOnly hora_inicio,
    TimeOnly hora_fim,
    int n_pessoas,
    List<string> servicos,
    string? mensagem,
    bool consentimento,
    string idioma = "pt",
    string? website = null);
