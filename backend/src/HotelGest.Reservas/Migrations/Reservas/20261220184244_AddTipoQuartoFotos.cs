using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelGest.Reservas.Migrations.Reservas
{
    /// <inheritdoc />
    public partial class AddTipoQuartoFotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tipo_quarto_foto",
                schema: "reservas",
                columns: table => new
                {
                    id_foto = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_tipo = table.Column<int>(type: "int", nullable: false),
                    caminho = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    legenda_pt = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    legenda_en = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    categoria = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ordem = table.Column<int>(type: "int", nullable: false),
                    principal = table.Column<bool>(type: "bit", nullable: false),
                    hash_conteudo = table.Column<string>(type: "char(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipo_quarto_foto", x => x.id_foto);
                    table.CheckConstraint("CK_tipo_quarto_foto_cat", "[categoria] IN ('quarto', 'casa_de_banho', 'sala', 'varanda', 'vista', 'outra')");
                    table.ForeignKey(
                        name: "FK_tipo_quarto_foto_tipo_quarto_id_tipo",
                        column: x => x.id_tipo,
                        principalSchema: "reservas",
                        principalTable: "tipo_quarto",
                        principalColumn: "id_tipo");
                });

            migrationBuilder.CreateIndex(
                name: "IX_tipo_quarto_foto_id_tipo_caminho",
                schema: "reservas",
                table: "tipo_quarto_foto",
                columns: new[] { "id_tipo", "caminho" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tipo_quarto_foto_id_tipo_hash_conteudo",
                schema: "reservas",
                table: "tipo_quarto_foto",
                columns: new[] { "id_tipo", "hash_conteudo" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tipo_quarto_foto",
                schema: "reservas");
        }
    }
}
