using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelGest.Reservas.Migrations.Reservas
{
    /// <inheritdoc />
    public partial class InitialReservas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "reservas");

            migrationBuilder.EnsureSchema(
                name: "publico");

            migrationBuilder.CreateTable(
                name: "chave_idempotencia",
                schema: "reservas",
                columns: table => new
                {
                    chave = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    status_code = table.Column<int>(type: "int", nullable: false),
                    resposta_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    criado_em = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chave_idempotencia", x => x.chave);
                });

            migrationBuilder.CreateTable(
                name: "cliente",
                schema: "reservas",
                columns: table => new
                {
                    id_cliente = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    bi_passaporte = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    nacionalidade = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    telefone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    data_registo = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    activo = table.Column<bool>(type: "bit", nullable: false),
                    tipo_documento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    data_nascimento = table.Column<DateOnly>(type: "date", nullable: true),
                    cidade_residencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    pais_residencia = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    empresa = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    nif = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cliente", x => x.id_cliente);
                });

            migrationBuilder.CreateTable(
                name: "configuracao_hotel",
                schema: "reservas",
                columns: table => new
                {
                    chave = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    valor = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    descricao = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    tipo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_configuracao_hotel", x => x.chave);
                });

            migrationBuilder.CreateTable(
                name: "contador_codigo",
                schema: "reservas",
                columns: table => new
                {
                    ano = table.Column<int>(type: "int", nullable: false),
                    ultimo = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contador_codigo", x => x.ano);
                });

            migrationBuilder.CreateTable(
                name: "evento_integracao",
                schema: "reservas",
                columns: table => new
                {
                    id_evento = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tipo = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    payload_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    criado_em = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    processado = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_evento_integracao", x => x.id_evento);
                    table.CheckConstraint("CK_evento_payload_json", "ISJSON([payload_json]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "fecho_caixa",
                schema: "reservas",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_funcionario = table.Column<int>(type: "int", nullable: false),
                    rowversion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    data = table.Column<DateOnly>(type: "date", nullable: false),
                    turno = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    total_numerario = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    total_tpa = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    total_transferencia = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    total_declarado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    diferenca = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fecho_caixa", x => x.id);
                    table.CheckConstraint("CK_fecho_caixa_totais", "[total_numerario] >= 0 AND [total_tpa] >= 0 AND [total_transferencia] >= 0 AND [total_declarado] >= 0");
                    table.ForeignKey(
                        name: "FK_fecho_caixa_funcionario_id_funcionario",
                        column: x => x.id_funcionario,
                        principalSchema: "rh",
                        principalTable: "funcionario",
                        principalColumn: "id_funcionario");
                });

            migrationBuilder.CreateTable(
                name: "fecho_dia",
                schema: "reservas",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    data = table.Column<DateOnly>(type: "date", nullable: false),
                    executado_em = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    id_utilizador = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fecho_dia", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "indicador_diario",
                schema: "reservas",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    data = table.Column<DateOnly>(type: "date", nullable: false),
                    quartos_ocupados = table.Column<int>(type: "int", nullable: false),
                    total_quartos = table.Column<int>(type: "int", nullable: false),
                    taxa_ocupacao = table.Column<int>(type: "int", nullable: false),
                    receita_alojamento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    adr = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    revpar = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    chegadas = table.Column<int>(type: "int", nullable: false),
                    partidas = table.Column<int>(type: "int", nullable: false),
                    no_shows = table.Column<int>(type: "int", nullable: false),
                    cancelamentos = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_indicador_diario", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "log_auditoria",
                schema: "reservas",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_utilizador = table.Column<int>(type: "int", nullable: true),
                    accao = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    entidade = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    id_entidade = table.Column<int>(type: "int", nullable: true),
                    antes_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    depois_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    data_hora = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ip = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_log_auditoria", x => x.id);
                    table.CheckConstraint("CK_log_antes_json", "[antes_json] IS NULL OR ISJSON([antes_json]) = 1");
                    table.CheckConstraint("CK_log_depois_json", "[depois_json] IS NULL OR ISJSON([depois_json]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "mensagem_contacto",
                schema: "publico",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    assunto = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    mensagem = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    data = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    lida = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mensagem_contacto", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "newsletter_subscricao",
                schema: "publico",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    consentimento = table.Column<bool>(type: "bit", nullable: false),
                    data = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_newsletter_subscricao", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tipo_quarto",
                schema: "reservas",
                columns: table => new
                {
                    id_tipo = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    designacao = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    descricao = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    capacidade = table.Column<int>(type: "int", nullable: false),
                    comodidades = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    imagem = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipo_quarto", x => x.id_tipo);
                    table.CheckConstraint("CK_tipo_quarto_capacidade", "[capacidade] >= 1");
                });

            migrationBuilder.CreateTable(
                name: "restricao_cliente",
                schema: "reservas",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_cliente = table.Column<int>(type: "int", nullable: false),
                    motivo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    data = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_restricao_cliente", x => x.id);
                    table.ForeignKey(
                        name: "FK_restricao_cliente_cliente_id_cliente",
                        column: x => x.id_cliente,
                        principalSchema: "reservas",
                        principalTable: "cliente",
                        principalColumn: "id_cliente");
                });

            migrationBuilder.CreateTable(
                name: "quarto",
                schema: "reservas",
                columns: table => new
                {
                    id_quarto = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    numero = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    andar = table.Column<int>(type: "int", nullable: false),
                    id_tipo = table.Column<int>(type: "int", nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    bloqueado_ate = table.Column<DateOnly>(type: "date", nullable: true),
                    motivo_bloqueio = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    activo = table.Column<bool>(type: "bit", nullable: false),
                    rowversion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quarto", x => x.id_quarto);
                    table.CheckConstraint("CK_quarto_estado", "[estado] IN ('livre', 'ocupado', 'por_limpar', 'manutencao')");
                    table.ForeignKey(
                        name: "FK_quarto_tipo_quarto_id_tipo",
                        column: x => x.id_tipo,
                        principalSchema: "reservas",
                        principalTable: "tipo_quarto",
                        principalColumn: "id_tipo");
                });

            migrationBuilder.CreateTable(
                name: "tarifa",
                schema: "reservas",
                columns: table => new
                {
                    id_tarifa = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_tipo = table.Column<int>(type: "int", nullable: false),
                    preco_noite = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    data_inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    data_fim = table.Column<DateOnly>(type: "date", nullable: false),
                    epoca = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tarifa", x => x.id_tarifa);
                    table.CheckConstraint("CK_tarifa_datas", "[data_fim] >= [data_inicio]");
                    table.CheckConstraint("CK_tarifa_epoca", "[epoca] IN ('baixa', 'alta')");
                    table.CheckConstraint("CK_tarifa_preco", "[preco_noite] >= 0");
                    table.ForeignKey(
                        name: "FK_tarifa_tipo_quarto_id_tipo",
                        column: x => x.id_tipo,
                        principalSchema: "reservas",
                        principalTable: "tipo_quarto",
                        principalColumn: "id_tipo");
                });

            migrationBuilder.CreateTable(
                name: "reserva",
                schema: "reservas",
                columns: table => new
                {
                    id_reserva = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    id_cliente = table.Column<int>(type: "int", nullable: false),
                    id_quarto = table.Column<int>(type: "int", nullable: false),
                    data_entrada = table.Column<DateOnly>(type: "date", nullable: false),
                    data_saida = table.Column<DateOnly>(type: "date", nullable: false),
                    n_hospedes = table.Column<int>(type: "int", nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    valor_total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    data_criacao = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    id_funcionario = table.Column<int>(type: "int", nullable: true),
                    origem = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    pedidos_especiais = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    desconto_percentagem = table.Column<int>(type: "int", nullable: false),
                    desconto_motivo = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    motivo_desconto = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    desconto_aprovado = table.Column<bool>(type: "bit", nullable: false),
                    motivo_cancelamento = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    data_cancelamento = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    expira_em = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    detalhe_noites_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    rotulo_versao = table.Column<int>(type: "int", nullable: false),
                    idioma = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    n_adultos = table.Column<int>(type: "int", nullable: false),
                    n_criancas = table.Column<int>(type: "int", nullable: false),
                    hora_chegada_prevista = table.Column<TimeOnly>(type: "time", nullable: true),
                    preferencias_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    transfer_aeroporto = table.Column<bool>(type: "bit", nullable: false),
                    voo_numero = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    voo_hora_chegada = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    aceite_politica = table.Column<bool>(type: "bit", nullable: false),
                    aceite_dados = table.Column<bool>(type: "bit", nullable: false),
                    metodo_sinal = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    observacoes_internas = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    idempotency_key = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    rowversion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reserva", x => x.id_reserva);
                    table.CheckConstraint("CK_reserva_adultos", "[n_adultos] >= 1");
                    table.CheckConstraint("CK_reserva_criancas", "[n_criancas] >= 0");
                    table.CheckConstraint("CK_reserva_datas", "[data_saida] > [data_entrada]");
                    table.CheckConstraint("CK_reserva_estado", "[estado] IN ('pendente', 'confirmada', 'cancelada', 'em_curso', 'concluida', 'no_show')");
                    table.CheckConstraint("CK_reserva_noites_json", "[detalhe_noites_json] IS NULL OR ISJSON([detalhe_noites_json]) = 1");
                    table.CheckConstraint("CK_reserva_origem", "[origem] IN ('site', 'recepcao', 'telefone', 'empresa')");
                    table.CheckConstraint("CK_reserva_pref_json", "[preferencias_json] IS NULL OR ISJSON([preferencias_json]) = 1");
                    table.CheckConstraint("CK_reserva_valor", "[valor_total] >= 0");
                    table.ForeignKey(
                        name: "FK_reserva_cliente_id_cliente",
                        column: x => x.id_cliente,
                        principalSchema: "reservas",
                        principalTable: "cliente",
                        principalColumn: "id_cliente");
                    table.ForeignKey(
                        name: "FK_reserva_funcionario_id_funcionario",
                        column: x => x.id_funcionario,
                        principalSchema: "rh",
                        principalTable: "funcionario",
                        principalColumn: "id_funcionario");
                    table.ForeignKey(
                        name: "FK_reserva_quarto_id_quarto",
                        column: x => x.id_quarto,
                        principalSchema: "reservas",
                        principalTable: "quarto",
                        principalColumn: "id_quarto");
                });

            migrationBuilder.CreateTable(
                name: "hospedagem",
                schema: "reservas",
                columns: table => new
                {
                    id_hospedagem = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_reserva = table.Column<int>(type: "int", nullable: true),
                    id_cliente = table.Column<int>(type: "int", nullable: false),
                    id_quarto = table.Column<int>(type: "int", nullable: false),
                    data_checkin = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    data_checkout = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    id_funcionario = table.Column<int>(type: "int", nullable: false),
                    hora_prevista_saida = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    observacoes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    caucao_valor = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    caucao_metodo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    taxa_checkin_antecipado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    taxa_checkout_tardio = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    conta_em_aberto = table.Column<bool>(type: "bit", nullable: false),
                    motivo_conta_aberta = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    rowversion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hospedagem", x => x.id_hospedagem);
                    table.CheckConstraint("CK_hospedagem_caucao", "[caucao_valor] >= 0");
                    table.CheckConstraint("CK_hospedagem_estado", "[estado] IN ('activa', 'encerrada')");
                    table.CheckConstraint("CK_hospedagem_taxas", "[taxa_checkin_antecipado] >= 0 AND [taxa_checkout_tardio] >= 0");
                    table.ForeignKey(
                        name: "FK_hospedagem_cliente_id_cliente",
                        column: x => x.id_cliente,
                        principalSchema: "reservas",
                        principalTable: "cliente",
                        principalColumn: "id_cliente");
                    table.ForeignKey(
                        name: "FK_hospedagem_funcionario_id_funcionario",
                        column: x => x.id_funcionario,
                        principalSchema: "rh",
                        principalTable: "funcionario",
                        principalColumn: "id_funcionario");
                    table.ForeignKey(
                        name: "FK_hospedagem_quarto_id_quarto",
                        column: x => x.id_quarto,
                        principalSchema: "reservas",
                        principalTable: "quarto",
                        principalColumn: "id_quarto");
                    table.ForeignKey(
                        name: "FK_hospedagem_reserva_id_reserva",
                        column: x => x.id_reserva,
                        principalSchema: "reservas",
                        principalTable: "reserva",
                        principalColumn: "id_reserva");
                });

            migrationBuilder.CreateTable(
                name: "reserva_crianca",
                schema: "reservas",
                columns: table => new
                {
                    id_reserva_crianca = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_reserva = table.Column<int>(type: "int", nullable: false),
                    idade = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reserva_crianca", x => x.id_reserva_crianca);
                    table.CheckConstraint("CK_reserva_crianca_idade", "[idade] >= 0 AND [idade] <= 17");
                    table.ForeignKey(
                        name: "FK_reserva_crianca_reserva_id_reserva",
                        column: x => x.id_reserva,
                        principalSchema: "reservas",
                        principalTable: "reserva",
                        principalColumn: "id_reserva");
                });

            migrationBuilder.CreateTable(
                name: "hospede_acompanhante",
                schema: "reservas",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_hospedagem = table.Column<int>(type: "int", nullable: false),
                    nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    bi_passaporte = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    data_nascimento = table.Column<DateOnly>(type: "date", nullable: true),
                    parentesco = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hospede_acompanhante", x => x.id);
                    table.ForeignKey(
                        name: "FK_hospede_acompanhante_hospedagem_id_hospedagem",
                        column: x => x.id_hospedagem,
                        principalSchema: "reservas",
                        principalTable: "hospedagem",
                        principalColumn: "id_hospedagem");
                });

            migrationBuilder.CreateTable(
                name: "pagamento",
                schema: "reservas",
                columns: table => new
                {
                    id_pagamento = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_reserva = table.Column<int>(type: "int", nullable: true),
                    id_hospedagem = table.Column<int>(type: "int", nullable: true),
                    valor = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    metodo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    numero_comprovativo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    motivo_estorno = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    data_pagamento = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    id_funcionario = table.Column<int>(type: "int", nullable: false),
                    rowversion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pagamento", x => x.id_pagamento);
                    table.CheckConstraint("CK_pagamento_estado", "[estado] IN ('confirmado', 'validado', 'por_validar', 'estornado')");
                    table.CheckConstraint("CK_pagamento_metodo", "[metodo] IN ('numerario', 'tpa', 'transferencia')");
                    table.CheckConstraint("CK_pagamento_tipo", "[tipo] IN ('sinal', 'final', 'reembolso', 'penalizacao')");
                    table.CheckConstraint("CK_pagamento_valor", "[valor] >= 0");
                    table.ForeignKey(
                        name: "FK_pagamento_funcionario_id_funcionario",
                        column: x => x.id_funcionario,
                        principalSchema: "rh",
                        principalTable: "funcionario",
                        principalColumn: "id_funcionario");
                    table.ForeignKey(
                        name: "FK_pagamento_hospedagem_id_hospedagem",
                        column: x => x.id_hospedagem,
                        principalSchema: "reservas",
                        principalTable: "hospedagem",
                        principalColumn: "id_hospedagem");
                    table.ForeignKey(
                        name: "FK_pagamento_reserva_id_reserva",
                        column: x => x.id_reserva,
                        principalSchema: "reservas",
                        principalTable: "reserva",
                        principalColumn: "id_reserva");
                });

            migrationBuilder.CreateIndex(
                name: "IX_cliente_bi_passaporte",
                schema: "reservas",
                table: "cliente",
                column: "bi_passaporte",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_evento_integracao_processado",
                schema: "reservas",
                table: "evento_integracao",
                column: "processado");

            migrationBuilder.CreateIndex(
                name: "IX_evento_integracao_tipo",
                schema: "reservas",
                table: "evento_integracao",
                column: "tipo");

            migrationBuilder.CreateIndex(
                name: "IX_fecho_caixa_id_funcionario",
                schema: "reservas",
                table: "fecho_caixa",
                column: "id_funcionario");

            migrationBuilder.CreateIndex(
                name: "IX_fecho_dia_data",
                schema: "reservas",
                table: "fecho_dia",
                column: "data",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_hospedagem_estado",
                schema: "reservas",
                table: "hospedagem",
                column: "estado");

            migrationBuilder.CreateIndex(
                name: "IX_hospedagem_id_cliente",
                schema: "reservas",
                table: "hospedagem",
                column: "id_cliente");

            migrationBuilder.CreateIndex(
                name: "IX_hospedagem_id_funcionario",
                schema: "reservas",
                table: "hospedagem",
                column: "id_funcionario");

            migrationBuilder.CreateIndex(
                name: "IX_hospedagem_id_reserva",
                schema: "reservas",
                table: "hospedagem",
                column: "id_reserva");

            migrationBuilder.CreateIndex(
                name: "UQ_hospedagem_quarto_activo",
                schema: "reservas",
                table: "hospedagem",
                column: "id_quarto",
                unique: true,
                filter: "[estado] = 'activa'");

            migrationBuilder.CreateIndex(
                name: "IX_hospede_acompanhante_id_hospedagem",
                schema: "reservas",
                table: "hospede_acompanhante",
                column: "id_hospedagem");

            migrationBuilder.CreateIndex(
                name: "IX_indicador_diario_data",
                schema: "reservas",
                table: "indicador_diario",
                column: "data",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_newsletter_subscricao_email",
                schema: "publico",
                table: "newsletter_subscricao",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pagamento_id_funcionario",
                schema: "reservas",
                table: "pagamento",
                column: "id_funcionario");

            migrationBuilder.CreateIndex(
                name: "IX_pagamento_id_hospedagem",
                schema: "reservas",
                table: "pagamento",
                column: "id_hospedagem");

            migrationBuilder.CreateIndex(
                name: "IX_pagamento_id_reserva",
                schema: "reservas",
                table: "pagamento",
                column: "id_reserva");

            migrationBuilder.CreateIndex(
                name: "IX_pagamento_numero_comprovativo",
                schema: "reservas",
                table: "pagamento",
                column: "numero_comprovativo",
                unique: true,
                filter: "[numero_comprovativo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_quarto_estado",
                schema: "reservas",
                table: "quarto",
                column: "estado");

            migrationBuilder.CreateIndex(
                name: "IX_quarto_id_tipo",
                schema: "reservas",
                table: "quarto",
                column: "id_tipo");

            migrationBuilder.CreateIndex(
                name: "IX_quarto_numero",
                schema: "reservas",
                table: "quarto",
                column: "numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_reserva_cliente",
                schema: "reservas",
                table: "reserva",
                column: "id_cliente");

            migrationBuilder.CreateIndex(
                name: "IX_reserva_codigo",
                schema: "reservas",
                table: "reserva",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_reserva_entrada",
                schema: "reservas",
                table: "reserva",
                column: "data_entrada");

            migrationBuilder.CreateIndex(
                name: "ix_reserva_estado",
                schema: "reservas",
                table: "reserva",
                column: "estado");

            migrationBuilder.CreateIndex(
                name: "IX_reserva_id_funcionario",
                schema: "reservas",
                table: "reserva",
                column: "id_funcionario");

            migrationBuilder.CreateIndex(
                name: "IX_reserva_idempotency_key",
                schema: "reservas",
                table: "reserva",
                column: "idempotency_key",
                unique: true,
                filter: "[idempotency_key] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_reserva_quarto_datas",
                schema: "reservas",
                table: "reserva",
                columns: new[] { "id_quarto", "data_entrada", "data_saida" });

            migrationBuilder.CreateIndex(
                name: "IX_reserva_crianca_id_reserva",
                schema: "reservas",
                table: "reserva_crianca",
                column: "id_reserva");

            migrationBuilder.CreateIndex(
                name: "IX_restricao_cliente_id_cliente",
                schema: "reservas",
                table: "restricao_cliente",
                column: "id_cliente");

            migrationBuilder.CreateIndex(
                name: "IX_tarifa_id_tipo",
                schema: "reservas",
                table: "tarifa",
                column: "id_tipo");

            migrationBuilder.CreateIndex(
                name: "IX_tipo_quarto_designacao",
                schema: "reservas",
                table: "tipo_quarto",
                column: "designacao",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "chave_idempotencia",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "configuracao_hotel",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "contador_codigo",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "evento_integracao",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "fecho_caixa",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "fecho_dia",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "hospede_acompanhante",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "indicador_diario",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "log_auditoria",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "mensagem_contacto",
                schema: "publico");

            migrationBuilder.DropTable(
                name: "newsletter_subscricao",
                schema: "publico");

            migrationBuilder.DropTable(
                name: "pagamento",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "reserva_crianca",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "restricao_cliente",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "tarifa",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "hospedagem",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "reserva",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "cliente",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "quarto",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "tipo_quarto",
                schema: "reservas");
        }
    }
}
