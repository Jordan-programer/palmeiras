using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelGest.Reservas.Migrations.Reservas
{
    /// <inheritdoc />
    public partial class AddRoomTypeSpecsAndAmenities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "acesso_lounge_executivo",
                schema: "reservas",
                table: "tipo_quarto",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "area_m2",
                schema: "reservas",
                table: "tipo_quarto",
                type: "decimal(5,1)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "camas_json",
                schema: "reservas",
                table: "tipo_quarto",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "camas_sofa",
                schema: "reservas",
                table: "tipo_quarto",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "entrada_privativa",
                schema: "reservas",
                table: "tipo_quarto",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "galeria_json",
                schema: "reservas",
                table: "tipo_quarto",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "jacuzzi",
                schema: "reservas",
                table: "tipo_quarto",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "kitchenette",
                schema: "reservas",
                table: "tipo_quarto",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "max_hospedes",
                schema: "reservas",
                table: "tipo_quarto",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "n_casas_banho",
                schema: "reservas",
                table: "tipo_quarto",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "n_quartos_dormir",
                schema: "reservas",
                table: "tipo_quarto",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "sala_estar",
                schema: "reservas",
                table: "tipo_quarto",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "sala_jantar",
                schema: "reservas",
                table: "tipo_quarto",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "varanda",
                schema: "reservas",
                table: "tipo_quarto",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "vista",
                schema: "reservas",
                table: "tipo_quarto",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "comodidade",
                schema: "reservas",
                columns: table => new
                {
                    id_comodidade = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    nome_pt = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    nome_en = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    categoria = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_comodidade", x => x.id_comodidade);
                    table.CheckConstraint("CK_comodidade_categoria", "[categoria] IN ('conforto', 'cozinha', 'tecnologia', 'vista', 'acesso')");
                });

            migrationBuilder.CreateTable(
                name: "tipo_quarto_comodidade",
                schema: "reservas",
                columns: table => new
                {
                    id_tipo = table.Column<int>(type: "int", nullable: false),
                    id_comodidade = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipo_quarto_comodidade", x => new { x.id_tipo, x.id_comodidade });
                    table.ForeignKey(
                        name: "FK_tipo_quarto_comodidade_comodidade_id_comodidade",
                        column: x => x.id_comodidade,
                        principalSchema: "reservas",
                        principalTable: "comodidade",
                        principalColumn: "id_comodidade");
                    table.ForeignKey(
                        name: "FK_tipo_quarto_comodidade_tipo_quarto_id_tipo",
                        column: x => x.id_tipo,
                        principalSchema: "reservas",
                        principalTable: "tipo_quarto",
                        principalColumn: "id_tipo");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_tipo_quarto_area",
                schema: "reservas",
                table: "tipo_quarto",
                sql: "[area_m2] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_tipo_quarto_camas_json",
                schema: "reservas",
                table: "tipo_quarto",
                sql: "ISJSON([camas_json]) = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_tipo_quarto_casas_banho",
                schema: "reservas",
                table: "tipo_quarto",
                sql: "[n_casas_banho] >= 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_tipo_quarto_galeria_json",
                schema: "reservas",
                table: "tipo_quarto",
                sql: "ISJSON([galeria_json]) = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_tipo_quarto_max_hospedes",
                schema: "reservas",
                table: "tipo_quarto",
                sql: "[max_hospedes] >= [capacidade]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_tipo_quarto_quartos_dormir",
                schema: "reservas",
                table: "tipo_quarto",
                sql: "[n_quartos_dormir] >= 1");

            migrationBuilder.CreateIndex(
                name: "IX_comodidade_codigo",
                schema: "reservas",
                table: "comodidade",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tipo_quarto_comodidade_id_comodidade",
                schema: "reservas",
                table: "tipo_quarto_comodidade",
                column: "id_comodidade");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tipo_quarto_comodidade",
                schema: "reservas");

            migrationBuilder.DropTable(
                name: "comodidade",
                schema: "reservas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_tipo_quarto_area",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropCheckConstraint(
                name: "CK_tipo_quarto_camas_json",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropCheckConstraint(
                name: "CK_tipo_quarto_casas_banho",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropCheckConstraint(
                name: "CK_tipo_quarto_galeria_json",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropCheckConstraint(
                name: "CK_tipo_quarto_max_hospedes",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropCheckConstraint(
                name: "CK_tipo_quarto_quartos_dormir",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "acesso_lounge_executivo",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "area_m2",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "camas_json",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "camas_sofa",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "entrada_privativa",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "galeria_json",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "jacuzzi",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "kitchenette",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "max_hospedes",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "n_casas_banho",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "n_quartos_dormir",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "sala_estar",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "sala_jantar",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "varanda",
                schema: "reservas",
                table: "tipo_quarto");

            migrationBuilder.DropColumn(
                name: "vista",
                schema: "reservas",
                table: "tipo_quarto");
        }
    }
}
