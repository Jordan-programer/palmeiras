using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelGest.Reservas.Migrations.Reservas
{
    /// <inheritdoc />
    public partial class AddJoolTravelEventsAndInbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_contador_codigo",
                schema: "reservas",
                table: "contador_codigo");

            migrationBuilder.AddColumn<string>(
                name: "prefixo",
                schema: "reservas",
                table: "contador_codigo",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "PK_contador_codigo",
                schema: "reservas",
                table: "contador_codigo",
                columns: new[] { "prefixo", "ano" });

            migrationBuilder.CreateTable(
                name: "boutique_marcacao",
                schema: "publico",
                columns: table => new
                {
                    id_marcacao = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    telefone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    data_hora = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    n_pessoas = table.Column<int>(type: "int", nullable: false),
                    tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    observacoes_internas = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    idempotency_key = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    data_criacao = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_boutique_marcacao", x => x.id_marcacao);
                    table.CheckConstraint("CK_boutique_estado", "[estado] IN ('nova', 'confirmada', 'realizada', 'cancelada', 'nao_compareceu')");
                    table.CheckConstraint("CK_boutique_pessoas", "[n_pessoas] >= 1 AND [n_pessoas] <= 10");
                    table.CheckConstraint("CK_boutique_tipo", "[tipo] IN ('visita', 'degustacao')");
                });

            migrationBuilder.CreateTable(
                name: "evento_sala",
                schema: "publico",
                columns: table => new
                {
                    id_sala = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    area_m2 = table.Column<decimal>(type: "decimal(6,1)", precision: 18, scale: 2, nullable: false),
                    descricao_pt = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    descricao_en = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    imagem = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_evento_sala", x => x.id_sala);
                });

            migrationBuilder.CreateTable(
                name: "jool_encomenda",
                schema: "publico",
                columns: table => new
                {
                    id_encomenda = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    telefone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    tipo_entrega = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    morada = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    data_pretendida = table.Column<DateOnly>(type: "date", nullable: false),
                    mensagem_cartao = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    observacoes_internas = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    idempotency_key = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    data_criacao = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_jool_encomenda", x => x.id_encomenda);
                    table.CheckConstraint("CK_jool_encomenda_entrega", "[tipo_entrega] IN ('levantamento', 'entrega')");
                    table.CheckConstraint("CK_jool_encomenda_estado", "[estado] IN ('nova', 'confirmada', 'em_preparacao', 'pronta', 'entregue', 'cancelada')");
                    table.CheckConstraint("CK_jool_encomenda_total", "[total] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "jool_produto",
                schema: "publico",
                columns: table => new
                {
                    id_produto = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    categoria = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nome_pt = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    nome_en = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    descricao_pt = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    descricao_en = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    n_pecas = table.Column<int>(type: "int", nullable: false),
                    preco = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    imagem = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    activo = table.Column<bool>(type: "bit", nullable: false),
                    disponivel_ate = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_jool_produto", x => x.id_produto);
                    table.CheckConstraint("CK_jool_produto_cat", "[categoria] IN ('caixa', 'colecao_oferta', 'sazonal')");
                    table.CheckConstraint("CK_jool_produto_pecas", "[n_pecas] >= 1");
                    table.CheckConstraint("CK_jool_produto_preco", "[preco] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "viagem_pedido",
                schema: "publico",
                columns: table => new
                {
                    id_pedido = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    telefone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    servicos_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    destino = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    data_partida = table.Column<DateOnly>(type: "date", nullable: true),
                    data_regresso = table.Column<DateOnly>(type: "date", nullable: true),
                    n_viajantes = table.Column<int>(type: "int", nullable: false),
                    orcamento_aproximado = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    mensagem = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    consentimento = table.Column<bool>(type: "bit", nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    notas_internas = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    idempotency_key = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    data_criacao = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_viagem_pedido", x => x.id_pedido);
                    table.CheckConstraint("CK_viagem_estado", "[estado] IN ('novo', 'em_contacto', 'proposta_enviada', 'fechado', 'cancelado')");
                    table.CheckConstraint("CK_viagem_servicos", "ISJSON([servicos_json]) = 1");
                    table.CheckConstraint("CK_viagem_viajantes", "[n_viajantes] >= 1");
                });

            migrationBuilder.CreateTable(
                name: "evento_pedido",
                schema: "publico",
                columns: table => new
                {
                    id_pedido = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    empresa = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    telefone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    tipo_evento = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    id_sala = table.Column<int>(type: "int", nullable: true),
                    data_evento = table.Column<DateOnly>(type: "date", nullable: false),
                    hora_inicio = table.Column<TimeOnly>(type: "time", nullable: false),
                    hora_fim = table.Column<TimeOnly>(type: "time", nullable: false),
                    n_pessoas = table.Column<int>(type: "int", nullable: false),
                    servicos_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    mensagem = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    consentimento = table.Column<bool>(type: "bit", nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    notas_internas = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    idempotency_key = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    data_criacao = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_evento_pedido", x => x.id_pedido);
                    table.CheckConstraint("CK_evento_estado", "[estado] IN ('novo', 'em_analise', 'proposta_enviada', 'confirmado', 'cancelado')");
                    table.CheckConstraint("CK_evento_pessoas", "[n_pessoas] >= 1");
                    table.CheckConstraint("CK_evento_servicos", "ISJSON([servicos_json]) = 1");
                    table.ForeignKey(
                        name: "FK_evento_pedido_evento_sala_id_sala",
                        column: x => x.id_sala,
                        principalSchema: "publico",
                        principalTable: "evento_sala",
                        principalColumn: "id_sala");
                });

            migrationBuilder.CreateTable(
                name: "evento_sala_capacidade",
                schema: "publico",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_sala = table.Column<int>(type: "int", nullable: false),
                    formato = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    capacidade = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_evento_sala_capacidade", x => x.id);
                    table.CheckConstraint("CK_evento_cap_formato", "[formato] IN ('teatro', 'escola', 'em_u', 'banquete', 'cocktail')");
                    table.CheckConstraint("CK_evento_cap_val", "[capacidade] >= 1");
                    table.ForeignKey(
                        name: "FK_evento_sala_capacidade_evento_sala_id_sala",
                        column: x => x.id_sala,
                        principalSchema: "publico",
                        principalTable: "evento_sala",
                        principalColumn: "id_sala");
                });

            migrationBuilder.CreateTable(
                name: "jool_encomenda_item",
                schema: "publico",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_encomenda = table.Column<int>(type: "int", nullable: false),
                    id_produto = table.Column<int>(type: "int", nullable: false),
                    quantidade = table.Column<int>(type: "int", nullable: false),
                    preco_unitario = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_jool_encomenda_item", x => x.id);
                    table.CheckConstraint("CK_jool_item_preco", "[preco_unitario] >= 0");
                    table.CheckConstraint("CK_jool_item_qtd", "[quantidade] >= 1");
                    table.ForeignKey(
                        name: "FK_jool_encomenda_item_jool_encomenda_id_encomenda",
                        column: x => x.id_encomenda,
                        principalSchema: "publico",
                        principalTable: "jool_encomenda",
                        principalColumn: "id_encomenda");
                    table.ForeignKey(
                        name: "FK_jool_encomenda_item_jool_produto_id_produto",
                        column: x => x.id_produto,
                        principalSchema: "publico",
                        principalTable: "jool_produto",
                        principalColumn: "id_produto");
                });

            migrationBuilder.CreateIndex(
                name: "IX_boutique_marcacao_codigo",
                schema: "publico",
                table: "boutique_marcacao",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_boutique_marcacao_idempotency_key",
                schema: "publico",
                table: "boutique_marcacao",
                column: "idempotency_key",
                unique: true,
                filter: "[idempotency_key] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_evento_pedido_codigo",
                schema: "publico",
                table: "evento_pedido",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_evento_pedido_id_sala",
                schema: "publico",
                table: "evento_pedido",
                column: "id_sala");

            migrationBuilder.CreateIndex(
                name: "IX_evento_pedido_idempotency_key",
                schema: "publico",
                table: "evento_pedido",
                column: "idempotency_key",
                unique: true,
                filter: "[idempotency_key] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_evento_sala_nome",
                schema: "publico",
                table: "evento_sala",
                column: "nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_evento_sala_capacidade_id_sala",
                schema: "publico",
                table: "evento_sala_capacidade",
                column: "id_sala");

            migrationBuilder.CreateIndex(
                name: "IX_jool_encomenda_codigo",
                schema: "publico",
                table: "jool_encomenda",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_jool_encomenda_idempotency_key",
                schema: "publico",
                table: "jool_encomenda",
                column: "idempotency_key",
                unique: true,
                filter: "[idempotency_key] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_jool_encomenda_item_id_encomenda",
                schema: "publico",
                table: "jool_encomenda_item",
                column: "id_encomenda");

            migrationBuilder.CreateIndex(
                name: "IX_jool_encomenda_item_id_produto",
                schema: "publico",
                table: "jool_encomenda_item",
                column: "id_produto");

            migrationBuilder.CreateIndex(
                name: "IX_viagem_pedido_codigo",
                schema: "publico",
                table: "viagem_pedido",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_viagem_pedido_idempotency_key",
                schema: "publico",
                table: "viagem_pedido",
                column: "idempotency_key",
                unique: true,
                filter: "[idempotency_key] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "boutique_marcacao",
                schema: "publico");

            migrationBuilder.DropTable(
                name: "evento_pedido",
                schema: "publico");

            migrationBuilder.DropTable(
                name: "evento_sala_capacidade",
                schema: "publico");

            migrationBuilder.DropTable(
                name: "jool_encomenda_item",
                schema: "publico");

            migrationBuilder.DropTable(
                name: "viagem_pedido",
                schema: "publico");

            migrationBuilder.DropTable(
                name: "evento_sala",
                schema: "publico");

            migrationBuilder.DropTable(
                name: "jool_encomenda",
                schema: "publico");

            migrationBuilder.DropTable(
                name: "jool_produto",
                schema: "publico");

            migrationBuilder.DropPrimaryKey(
                name: "PK_contador_codigo",
                schema: "reservas",
                table: "contador_codigo");

            migrationBuilder.DropColumn(
                name: "prefixo",
                schema: "reservas",
                table: "contador_codigo");

            migrationBuilder.AddPrimaryKey(
                name: "PK_contador_codigo",
                schema: "reservas",
                table: "contador_codigo",
                column: "ano");
        }
    }
}
