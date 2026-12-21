using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelGest.Reservas.Entities;

[Table("configuracao_hotel")]
public sealed class ConfiguracaoHotel
{
    [Key]
    [Column("chave")]
    [MaxLength(80)]
    public string Chave { get; set; } = string.Empty;

    [Column("valor")]
    [MaxLength(255)]
    public string Valor { get; set; } = string.Empty;

    [Column("descricao")]
    public string Descricao { get; set; } = string.Empty;

    [Column("tipo")]
    [MaxLength(30)]
    public string Tipo { get; set; } = "str";
}

[Table("cliente")]
public sealed class Cliente
{
    [Key]
    [Column("id_cliente")]
    public int IdCliente { get; set; }

    [Column("nome")]
    [MaxLength(150)]
    public string Nome { get; set; } = string.Empty;

    [Column("bi_passaporte")]
    [MaxLength(30)]
    public string BiPassaporte { get; set; } = string.Empty;

    [Column("nacionalidade")]
    [MaxLength(80)]
    public string Nacionalidade { get; set; } = string.Empty;

    [Column("telefone")]
    [MaxLength(30)]
    public string Telefone { get; set; } = string.Empty;

    [Column("email")]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Column("data_registo")]
    public DateTime DataRegisto { get; set; } = DateTime.UtcNow;

    [Column("activo")]
    public bool Activo { get; set; } = true;

    [Column("tipo_documento")]
    [MaxLength(20)]
    public string TipoDocumento { get; set; } = "BI";

    [Column("data_nascimento")]
    public DateOnly? DataNascimento { get; set; }

    [Column("cidade_residencia")]
    [MaxLength(100)]
    public string? CidadeResidencia { get; set; }

    [Column("pais_residencia")]
    [MaxLength(80)]
    public string? PaisResidencia { get; set; }

    [Column("empresa")]
    [MaxLength(150)]
    public string? Empresa { get; set; }

    [Column("nif")]
    [MaxLength(40)]
    public string? Nif { get; set; }

    public ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
    public ICollection<Hospedagem> Hospedagens { get; set; } = new List<Hospedagem>();
    public ICollection<RestricaoCliente> Restricoes { get; set; } = new List<RestricaoCliente>();
}

[Table("restricao_cliente")]
public sealed class RestricaoCliente
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("id_cliente")]
    public int IdCliente { get; set; }

    [Column("motivo")]
    public string Motivo { get; set; } = string.Empty;

    [Column("data")]
    public DateTime Data { get; set; } = DateTime.UtcNow;

    [Column("activo")]
    public bool Activo { get; set; } = true;

    [ForeignKey(nameof(IdCliente))]
    public Cliente Cliente { get; set; } = null!;
}

[Table("tipo_quarto")]
public sealed class TipoQuarto
{
    [Key]
    [Column("id_tipo")]
    public int IdTipo { get; set; }

    [Column("designacao")]
    [MaxLength(100)]
    public string Designacao { get; set; } = string.Empty;

    [Column("descricao")]
    public string Descricao { get; set; } = string.Empty;

    [Column("capacidade")]
    public int Capacidade { get; set; }

    [Column("comodidades")]
    public string Comodidades { get; set; } = string.Empty;

    [Column("imagem")]
    [MaxLength(255)]
    public string Imagem { get; set; } = string.Empty;

    [Column("activo")]
    public bool Activo { get; set; } = true;

    [Column("area_m2")]
    public decimal AreaM2 { get; set; } = 30m;

    [Column("n_quartos_dormir")]
    public int NQuartosDormir { get; set; } = 1;

    [Column("n_casas_banho")]
    public int NCasasBanho { get; set; } = 1;

    [Column("camas_json")]
    public string CamasJson { get; set; } = "[]";

    [Column("camas_sofa")]
    public int CamasSofa { get; set; }

    [Column("max_hospedes")]
    public int MaxHospedes { get; set; } = 2;

    [Column("vista")]
    [MaxLength(30)]
    public string Vista { get; set; } = "piscina";

    [Column("entrada_privativa")]
    public bool EntradaPrivativa { get; set; }

    [Column("varanda")]
    public bool Varanda { get; set; }

    [Column("jacuzzi")]
    public bool Jacuzzi { get; set; }

    [Column("acesso_lounge_executivo")]
    public bool AcessoLoungeExecutivo { get; set; }

    [Column("sala_estar")]
    public bool SalaEstar { get; set; } = true;

    [Column("sala_jantar")]
    public bool SalaJantar { get; set; }

    [Column("kitchenette")]
    public bool Kitchenette { get; set; }

    [Column("galeria_json")]
    public string GaleriaJson { get; set; } = "[]";

    public ICollection<Tarifa> Tarifas { get; set; } = new List<Tarifa>();
    public ICollection<Quarto> Quartos { get; set; } = new List<Quarto>();
    public ICollection<TipoQuartoComodidade> TipoQuartoComodidades { get; set; } = new List<TipoQuartoComodidade>();
    public ICollection<TipoQuartoFoto> Fotos { get; set; } = new List<TipoQuartoFoto>();
}

[Table("tipo_quarto_foto")]
public sealed class TipoQuartoFoto
{
    [Key]
    [Column("id_foto")]
    public int IdFoto { get; set; }

    [Column("id_tipo")]
    public int IdTipo { get; set; }

    [Column("caminho")]
    [MaxLength(300)]
    public string Caminho { get; set; } = string.Empty;

    [Column("legenda_pt")]
    [MaxLength(200)]
    public string LegendaPt { get; set; } = string.Empty;

    [Column("legenda_en")]
    [MaxLength(200)]
    public string LegendaEn { get; set; } = string.Empty;

    [Column("categoria")]
    [MaxLength(20)]
    public string Categoria { get; set; } = "quarto";

    [Column("ordem")]
    public int Ordem { get; set; }

    [Column("principal")]
    public bool Principal { get; set; }

    [Column("hash_conteudo")]
    [MaxLength(64)]
    public string HashConteudo { get; set; } = string.Empty;

    [ForeignKey(nameof(IdTipo))]
    public TipoQuarto TipoQuarto { get; set; } = null!;
}

[Table("comodidade")]
public sealed class Comodidade
{
    [Key]
    [Column("id_comodidade")]
    public int IdComodidade { get; set; }

    [Column("codigo")]
    [MaxLength(60)]
    public string Codigo { get; set; } = string.Empty;

    [Column("nome_pt")]
    [MaxLength(120)]
    public string NomePt { get; set; } = string.Empty;

    [Column("nome_en")]
    [MaxLength(120)]
    public string NomeEn { get; set; } = string.Empty;

    [Column("categoria")]
    [MaxLength(30)]
    public string Categoria { get; set; } = "conforto";

    public ICollection<TipoQuartoComodidade> TipoQuartoComodidades { get; set; } = new List<TipoQuartoComodidade>();
}

[Table("tipo_quarto_comodidade")]
public sealed class TipoQuartoComodidade
{
    [Column("id_tipo")]
    public int IdTipo { get; set; }

    [Column("id_comodidade")]
    public int IdComodidade { get; set; }

    [ForeignKey(nameof(IdTipo))]
    public TipoQuarto TipoQuarto { get; set; } = null!;

    [ForeignKey(nameof(IdComodidade))]
    public Comodidade Comodidade { get; set; } = null!;
}

[Table("tarifa")]
public sealed class Tarifa
{
    [Key]
    [Column("id_tarifa")]
    public int IdTarifa { get; set; }

    [Column("id_tipo")]
    public int IdTipo { get; set; }

    [Column("preco_noite")]
    public decimal PrecoNoite { get; set; }

    [Column("data_inicio")]
    public DateOnly DataInicio { get; set; }

    [Column("data_fim")]
    public DateOnly DataFim { get; set; }

    [Column("epoca")]
    [MaxLength(30)]
    public string Epoca { get; set; } = "baixa";

    [ForeignKey(nameof(IdTipo))]
    public TipoQuarto TipoQuarto { get; set; } = null!;
}

[Table("quarto")]
public sealed class Quarto
{
    [Key]
    [Column("id_quarto")]
    public int IdQuarto { get; set; }

    [Column("numero")]
    [MaxLength(20)]
    public string Numero { get; set; } = string.Empty;

    [Column("andar")]
    public int Andar { get; set; }

    [Column("id_tipo")]
    public int IdTipo { get; set; }

    [Column("estado")]
    [MaxLength(20)]
    public string Estado { get; set; } = "livre";

    [Column("bloqueado_ate")]
    public DateOnly? BloqueadoAte { get; set; }

    [Column("motivo_bloqueio")]
    public string? MotivoBloqueio { get; set; }

    [Column("activo")]
    public bool Activo { get; set; } = true;

    [Timestamp]
    [Column("rowversion")]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    [ForeignKey(nameof(IdTipo))]
    public TipoQuarto TipoQuarto { get; set; } = null!;

    public ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
    public ICollection<Hospedagem> Hospedagens { get; set; } = new List<Hospedagem>();
}

[Table("reserva")]
public sealed class Reserva
{
    [Key]
    [Column("id_reserva")]
    public int IdReserva { get; set; }

    [Column("codigo")]
    [MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Column("id_cliente")]
    public int IdCliente { get; set; }

    [Column("id_quarto")]
    public int IdQuarto { get; set; }

    [Column("data_entrada")]
    public DateOnly DataEntrada { get; set; }

    [Column("data_saida")]
    public DateOnly DataSaida { get; set; }

    [Column("n_hospedes")]
    public int NHospedes { get; set; }

    [Column("estado")]
    [MaxLength(20)]
    public string Estado { get; set; } = "pendente";

    [Column("valor_total")]
    public decimal ValorTotal { get; set; }

    [Column("data_criacao")]
    public DateTime DataCriacao { get; set; } = DateTime.UtcNow;

    [Column("id_funcionario")]
    public int? IdFuncionario { get; set; }

    [Column("origem")]
    [MaxLength(20)]
    public string Origem { get; set; } = "recepcao";

    [Column("pedidos_especiais")]
    [MaxLength(300)]
    public string? PedidosEspeciais { get; set; }

    [Column("desconto_percentagem")]
    public int DescontoPercentagem { get; set; }

    [Column("desconto_motivo")]
    [MaxLength(255)]
    public string? DescontoMotivo { get; set; }

    [Column("motivo_desconto")]
    public string? MotivoDesconto { get; set; }

    [Column("desconto_aprovado")]
    public bool DescontoAprovado { get; set; } = true;

    [Column("motivo_cancelamento")]
    public string? MotivoCancelamento { get; set; }

    [Column("data_cancelamento")]
    public DateTime? DataCancelamento { get; set; }

    [Column("expira_em")]
    public DateTime? ExpiraEm { get; set; }

    [Column("detalhe_noites_json")]
    public string? DetalheNoitesJson { get; set; }

    [Column("rotulo_versao")]
    public int RotuloVersao { get; set; } = 1;

    [Column("idioma")]
    [MaxLength(5)]
    public string Idioma { get; set; } = "pt";

    [Column("n_adultos")]
    public int NAdultos { get; set; } = 1;

    [Column("n_criancas")]
    public int NCriancas { get; set; }

    [Column("hora_chegada_prevista")]
    public TimeOnly? HoraChegadaPrevista { get; set; }

    [Column("preferencias_json")]
    public string? PreferenciasJson { get; set; }

    [Column("transfer_aeroporto")]
    public bool TransferAeroporto { get; set; }

    [Column("voo_numero")]
    [MaxLength(40)]
    public string? VooNumero { get; set; }

    [Column("voo_hora_chegada")]
    public DateTime? VooHoraChegada { get; set; }

    [Column("aceite_politica")]
    public bool AceitePolitica { get; set; } = true;

    [Column("aceite_dados")]
    public bool AceiteDados { get; set; } = true;

    [Column("metodo_sinal")]
    [MaxLength(20)]
    public string? MetodoSinal { get; set; }

    [Column("observacoes_internas")]
    [MaxLength(1000)]
    public string? ObservacoesInternas { get; set; }

    [Column("idempotency_key")]
    [MaxLength(80)]
    public string? IdempotencyKey { get; set; }

    [Timestamp]
    [Column("rowversion")]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    [ForeignKey(nameof(IdCliente))]
    public Cliente Cliente { get; set; } = null!;

    [ForeignKey(nameof(IdQuarto))]
    public Quarto Quarto { get; set; } = null!;

    public ICollection<Pagamento> Pagamentos { get; set; } = new List<Pagamento>();
    public ICollection<ReservaCrianca> Criancas { get; set; } = new List<ReservaCrianca>();
}

[Table("reserva_crianca")]
public sealed class ReservaCrianca
{
    [Key]
    [Column("id_reserva_crianca")]
    public int IdReservaCrianca { get; set; }

    [Column("id_reserva")]
    public int IdReserva { get; set; }

    [Column("idade")]
    public int Idade { get; set; }

    [ForeignKey(nameof(IdReserva))]
    public Reserva Reserva { get; set; } = null!;
}

[Table("hospedagem")]
public sealed class Hospedagem
{
    [Key]
    [Column("id_hospedagem")]
    public int IdHospedagem { get; set; }

    [Column("id_reserva")]
    public int? IdReserva { get; set; }

    [Column("id_cliente")]
    public int IdCliente { get; set; }

    [Column("id_quarto")]
    public int IdQuarto { get; set; }

    [Column("data_checkin")]
    public DateTime DataCheckin { get; set; } = DateTime.UtcNow;

    [Column("data_checkout")]
    public DateTime? DataCheckout { get; set; }

    [Column("estado")]
    [MaxLength(20)]
    public string Estado { get; set; } = "activa";

    [Column("id_funcionario")]
    public int IdFuncionario { get; set; }

    [Column("hora_prevista_saida")]
    [MaxLength(10)]
    public string? HoraPrevistaSaida { get; set; }

    [Column("observacoes")]
    [MaxLength(1000)]
    public string? Observacoes { get; set; }

    [Column("caucao_valor")]
    public decimal CaucaoValor { get; set; }

    [Column("caucao_metodo")]
    [MaxLength(20)]
    public string? CaucaoMetodo { get; set; }

    [Column("taxa_checkin_antecipado")]
    public decimal TaxaCheckinAntecipado { get; set; }

    [Column("taxa_checkout_tardio")]
    public decimal TaxaCheckoutTardio { get; set; }

    [Column("conta_em_aberto")]
    public bool ContaEmAberto { get; set; }

    [Column("motivo_conta_aberta")]
    [MaxLength(500)]
    public string? MotivoContaAberta { get; set; }

    [Timestamp]
    [Column("rowversion")]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    [ForeignKey(nameof(IdReserva))]
    public Reserva? Reserva { get; set; }

    [ForeignKey(nameof(IdCliente))]
    public Cliente Cliente { get; set; } = null!;

    [ForeignKey(nameof(IdQuarto))]
    public Quarto Quarto { get; set; } = null!;

    public ICollection<Pagamento> Pagamentos { get; set; } = new List<Pagamento>();
    public ICollection<HospedeAcompanhante> Acompanhantes { get; set; } = new List<HospedeAcompanhante>();
}

[Table("hospede_acompanhante")]
public sealed class HospedeAcompanhante
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("id_hospedagem")]
    public int IdHospedagem { get; set; }

    [Column("nome")]
    [MaxLength(150)]
    public string Nome { get; set; } = string.Empty;

    [Column("bi_passaporte")]
    [MaxLength(60)]
    public string? BiPassaporte { get; set; }

    [Column("data_nascimento")]
    public DateOnly? DataNascimento { get; set; }

    [Column("parentesco")]
    [MaxLength(60)]
    public string? Parentesco { get; set; }

    [ForeignKey(nameof(IdHospedagem))]
    public Hospedagem Hospedagem { get; set; } = null!;
}

[Table("pagamento")]
public sealed class Pagamento
{
    [Key]
    [Column("id_pagamento")]
    public int IdPagamento { get; set; }

    [Column("id_reserva")]
    public int? IdReserva { get; set; }

    [Column("id_hospedagem")]
    public int? IdHospedagem { get; set; }

    [Column("valor")]
    public decimal Valor { get; set; }

    [Column("metodo")]
    [MaxLength(20)]
    public string Metodo { get; set; } = "tpa";

    [Column("tipo")]
    [MaxLength(20)]
    public string Tipo { get; set; } = "sinal";

    [Column("estado")]
    [MaxLength(20)]
    public string Estado { get; set; } = "confirmado";

    [Column("numero_comprovativo")]
    [MaxLength(30)]
    public string? NumeroComprovativo { get; set; }

    [Column("motivo_estorno")]
    public string? MotivoEstorno { get; set; }

    [Column("data_pagamento")]
    public DateTime DataPagamento { get; set; } = DateTime.UtcNow;

    [Column("id_funcionario")]
    public int IdFuncionario { get; set; }

    [Timestamp]
    [Column("rowversion")]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    [ForeignKey(nameof(IdReserva))]
    public Reserva? Reserva { get; set; }

    [ForeignKey(nameof(IdHospedagem))]
    public Hospedagem? Hospedagem { get; set; }
}

[Table("log_auditoria")]
public sealed class LogAuditoria
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("id_utilizador")]
    public int? IdUtilizador { get; set; }

    [Column("accao")]
    [MaxLength(80)]
    public string Accao { get; set; } = string.Empty;

    [Column("entidade")]
    [MaxLength(60)]
    public string Entidade { get; set; } = string.Empty;

    [Column("id_entidade")]
    public int? IdEntidade { get; set; }

    [Column("antes_json")]
    public string? AntesJson { get; set; }

    [Column("depois_json")]
    public string? DepoisJson { get; set; }

    [Column("data_hora")]
    public DateTime DataHora { get; set; } = DateTime.UtcNow;

    [Column("ip")]
    [MaxLength(64)]
    public string? Ip { get; set; }
}

[Table("fecho_caixa")]
public sealed class FechoCaixa
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("id_funcionario")]
    public int IdFuncionario { get; set; }

    [Timestamp]
    [Column("rowversion")]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    [Column("data")]
    public DateOnly Data { get; set; }

    [Column("turno")]
    [MaxLength(30)]
    public string Turno { get; set; } = "manha";

    [Column("total_numerario")]
    public decimal TotalNumerario { get; set; }

    [Column("total_tpa")]
    public decimal TotalTpa { get; set; }

    [Column("total_transferencia")]
    public decimal TotalTransferencia { get; set; }

    [Column("total_declarado")]
    public decimal TotalDeclarado { get; set; }

    [Column("diferenca")]
    public decimal Diferenca { get; set; }

    [Column("estado")]
    [MaxLength(20)]
    public string Estado { get; set; } = "fechado";
}

[Table("indicador_diario")]
public sealed class IndicadorDiario
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("data")]
    public DateOnly Data { get; set; }

    [Column("quartos_ocupados")]
    public int QuartosOcupados { get; set; }

    [Column("total_quartos")]
    public int TotalQuartos { get; set; }

    [Column("taxa_ocupacao")]
    public int TaxaOcupacao { get; set; }

    [Column("receita_alojamento")]
    public decimal ReceitaAlojamento { get; set; }

    [Column("adr")]
    public decimal Adr { get; set; }

    [Column("revpar")]
    public decimal Revpar { get; set; }

    [Column("chegadas")]
    public int Chegadas { get; set; }

    [Column("partidas")]
    public int Partidas { get; set; }

    [Column("no_shows")]
    public int NoShows { get; set; }

    [Column("cancelamentos")]
    public int Cancelamentos { get; set; }
}

[Table("contador_codigo")]
public sealed class ContadorCodigo
{
    [Column("prefixo")]
    [MaxLength(10)]
    public string Prefixo { get; set; } = "PSH";

    [Column("ano")]
    public int Ano { get; set; }

    [Column("ultimo")]
    public int Ultimo { get; set; }
}

[Table("chave_idempotencia")]
public sealed class ChaveIdempotencia
{
    [Key]
    [Column("chave")]
    [MaxLength(100)]
    public string Chave { get; set; } = string.Empty;

    [Column("status_code")]
    public int StatusCode { get; set; }

    [Column("resposta_json")]
    public string RespostaJson { get; set; } = "{}";

    [Column("criado_em")]
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}

[Table("newsletter_subscricao")]
public sealed class NewsletterSubscricao
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("email")]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Column("consentimento")]
    public bool Consentimento { get; set; } = true;

    [Column("data")]
    public DateTime Data { get; set; } = DateTime.UtcNow;
}

[Table("mensagem_contacto")]
public sealed class MensagemContacto
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("nome")]
    [MaxLength(150)]
    public string Nome { get; set; } = string.Empty;

    [Column("email")]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Column("assunto")]
    [MaxLength(200)]
    public string Assunto { get; set; } = string.Empty;

    [Column("mensagem")]
    public string Mensagem { get; set; } = string.Empty;

    [Column("data")]
    public DateTime Data { get; set; } = DateTime.UtcNow;

    [Column("lida")]
    public bool Lida { get; set; }
}

[Table("jool_produto")]
public sealed class JoolProduto
{
    [Key]
    [Column("id_produto")]
    public int IdProduto { get; set; }

    [Column("categoria")]
    [MaxLength(20)]
    public string Categoria { get; set; } = "caixa";

    [Column("nome_pt")]
    [MaxLength(150)]
    public string NomePt { get; set; } = string.Empty;

    [Column("nome_en")]
    [MaxLength(150)]
    public string NomeEn { get; set; } = string.Empty;

    [Column("descricao_pt")]
    [MaxLength(500)]
    public string DescricaoPt { get; set; } = string.Empty;

    [Column("descricao_en")]
    [MaxLength(500)]
    public string DescricaoEn { get; set; } = string.Empty;

    [Column("n_pecas")]
    public int NPecas { get; set; }

    [Column("preco")]
    public decimal Preco { get; set; }

    [Column("imagem")]
    [MaxLength(255)]
    public string Imagem { get; set; } = string.Empty;

    [Column("activo")]
    public bool Activo { get; set; } = true;

    [Column("disponivel_ate")]
    public DateOnly? DisponivelAte { get; set; }
}

[Table("jool_encomenda")]
public sealed class JoolEncomenda
{
    [Key]
    [Column("id_encomenda")]
    public int IdEncomenda { get; set; }

    [Column("codigo")]
    [MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Column("nome")]
    [MaxLength(150)]
    public string Nome { get; set; } = string.Empty;

    [Column("telefone")]
    [MaxLength(30)]
    public string Telefone { get; set; } = string.Empty;

    [Column("email")]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Column("tipo_entrega")]
    [MaxLength(20)]
    public string TipoEntrega { get; set; } = "levantamento";

    [Column("morada")]
    [MaxLength(300)]
    public string? Morada { get; set; }

    [Column("data_pretendida")]
    public DateOnly DataPretendida { get; set; }

    [Column("mensagem_cartao")]
    [MaxLength(300)]
    public string? MensagemCartao { get; set; }

    [Column("estado")]
    [MaxLength(20)]
    public string Estado { get; set; } = "nova";

    [Column("total")]
    public decimal Total { get; set; }

    [Column("observacoes_internas")]
    [MaxLength(1000)]
    public string? ObservacoesInternas { get; set; }

    [Column("idempotency_key")]
    [MaxLength(80)]
    public string? IdempotencyKey { get; set; }

    [Column("data_criacao")]
    public DateTime DataCriacao { get; set; } = DateTime.UtcNow;

    public ICollection<JoolEncomendaItem> Itens { get; set; } = new List<JoolEncomendaItem>();
}

[Table("jool_encomenda_item")]
public sealed class JoolEncomendaItem
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("id_encomenda")]
    public int IdEncomenda { get; set; }

    [Column("id_produto")]
    public int IdProduto { get; set; }

    [Column("quantidade")]
    public int Quantidade { get; set; }

    [Column("preco_unitario")]
    public decimal PrecoUnitario { get; set; }

    [ForeignKey(nameof(IdEncomenda))]
    public JoolEncomenda Encomenda { get; set; } = null!;

    [ForeignKey(nameof(IdProduto))]
    public JoolProduto Produto { get; set; } = null!;
}

[Table("boutique_marcacao")]
public sealed class BoutiqueMarcacao
{
    [Key]
    [Column("id_marcacao")]
    public int IdMarcacao { get; set; }

    [Column("codigo")]
    [MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Column("nome")]
    [MaxLength(150)]
    public string Nome { get; set; } = string.Empty;

    [Column("telefone")]
    [MaxLength(30)]
    public string Telefone { get; set; } = string.Empty;

    [Column("email")]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Column("data_hora")]
    public DateTime DataHora { get; set; }

    [Column("n_pessoas")]
    public int NPessoas { get; set; }

    [Column("tipo")]
    [MaxLength(20)]
    public string Tipo { get; set; } = "visita";

    [Column("estado")]
    [MaxLength(20)]
    public string Estado { get; set; } = "nova";

    [Column("observacoes_internas")]
    [MaxLength(1000)]
    public string? ObservacoesInternas { get; set; }

    [Column("idempotency_key")]
    [MaxLength(80)]
    public string? IdempotencyKey { get; set; }

    [Column("data_criacao")]
    public DateTime DataCriacao { get; set; } = DateTime.UtcNow;
}

[Table("viagem_pedido")]
public sealed class ViagemPedido
{
    [Key]
    [Column("id_pedido")]
    public int IdPedido { get; set; }

    [Column("codigo")]
    [MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Column("nome")]
    [MaxLength(150)]
    public string Nome { get; set; } = string.Empty;

    [Column("telefone")]
    [MaxLength(30)]
    public string Telefone { get; set; } = string.Empty;

    [Column("email")]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Column("servicos_json")]
    public string ServicosJson { get; set; } = "[]";

    [Column("destino")]
    [MaxLength(200)]
    public string Destino { get; set; } = string.Empty;

    [Column("data_partida")]
    public DateOnly? DataPartida { get; set; }

    [Column("data_regresso")]
    public DateOnly? DataRegresso { get; set; }

    [Column("n_viajantes")]
    public int NViajantes { get; set; } = 1;

    [Column("orcamento_aproximado")]
    [MaxLength(100)]
    public string? OrcamentoAproximado { get; set; }

    [Column("mensagem")]
    [MaxLength(1000)]
    public string? Mensagem { get; set; }

    [Column("consentimento")]
    public bool Consentimento { get; set; } = true;

    [Column("estado")]
    [MaxLength(20)]
    public string Estado { get; set; } = "novo";

    [Column("notas_internas")]
    [MaxLength(1000)]
    public string? NotasInternas { get; set; }

    [Column("idempotency_key")]
    [MaxLength(80)]
    public string? IdempotencyKey { get; set; }

    [Column("data_criacao")]
    public DateTime DataCriacao { get; set; } = DateTime.UtcNow;
}

[Table("evento_sala")]
public sealed class EventoSala
{
    [Key]
    [Column("id_sala")]
    public int IdSala { get; set; }

    [Column("nome")]
    [MaxLength(100)]
    public string Nome { get; set; } = string.Empty;

    [Column("area_m2")]
    public decimal AreaM2 { get; set; }

    [Column("descricao_pt")]
    [MaxLength(500)]
    public string DescricaoPt { get; set; } = string.Empty;

    [Column("descricao_en")]
    [MaxLength(500)]
    public string DescricaoEn { get; set; } = string.Empty;

    [Column("imagem")]
    [MaxLength(255)]
    public string Imagem { get; set; } = string.Empty;

    [Column("activo")]
    public bool Activo { get; set; } = true;

    public ICollection<EventoSalaCapacidade> Capacidades { get; set; } = new List<EventoSalaCapacidade>();
}

[Table("evento_sala_capacidade")]
public sealed class EventoSalaCapacidade
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("id_sala")]
    public int IdSala { get; set; }

    [Column("formato")]
    [MaxLength(20)]
    public string Formato { get; set; } = "teatro";

    [Column("capacidade")]
    public int Capacidade { get; set; }

    [ForeignKey(nameof(IdSala))]
    public EventoSala Sala { get; set; } = null!;
}

[Table("evento_pedido")]
public sealed class EventoPedido
{
    [Key]
    [Column("id_pedido")]
    public int IdPedido { get; set; }

    [Column("codigo")]
    [MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Column("nome")]
    [MaxLength(150)]
    public string Nome { get; set; } = string.Empty;

    [Column("empresa")]
    [MaxLength(150)]
    public string? Empresa { get; set; }

    [Column("telefone")]
    [MaxLength(30)]
    public string Telefone { get; set; } = string.Empty;

    [Column("email")]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Column("tipo_evento")]
    [MaxLength(30)]
    public string TipoEvento { get; set; } = "conferencia";

    [Column("id_sala")]
    public int? IdSala { get; set; }

    [Column("data_evento")]
    public DateOnly DataEvento { get; set; }

    [Column("hora_inicio")]
    public TimeOnly HoraInicio { get; set; }

    [Column("hora_fim")]
    public TimeOnly HoraFim { get; set; }

    [Column("n_pessoas")]
    public int NPessoas { get; set; }

    [Column("servicos_json")]
    public string ServicosJson { get; set; } = "[]";

    [Column("mensagem")]
    [MaxLength(1000)]
    public string? Mensagem { get; set; }

    [Column("consentimento")]
    public bool Consentimento { get; set; } = true;

    [Column("estado")]
    [MaxLength(20)]
    public string Estado { get; set; } = "novo";

    [Column("notas_internas")]
    [MaxLength(1000)]
    public string? NotasInternas { get; set; }

    [Column("idempotency_key")]
    [MaxLength(80)]
    public string? IdempotencyKey { get; set; }

    [Column("data_criacao")]
    public DateTime DataCriacao { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(IdSala))]
    public EventoSala? Sala { get; set; }
}

[Table("fecho_dia")]
public sealed class FechoDia
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("data")]
    public DateOnly Data { get; set; }

    [Column("executado_em")]
    public DateTime ExecutadoEm { get; set; } = DateTime.UtcNow;

    [Column("id_utilizador")]
    public int? IdUtilizador { get; set; }
}
