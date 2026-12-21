using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelGest.Auth.Migrations.Auth
{
    /// <inheritdoc />
    public partial class InitialAuth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "rh");

            migrationBuilder.EnsureSchema(
                name: "auth");

            migrationBuilder.CreateTable(
                name: "funcionario",
                schema: "rh",
                columns: table => new
                {
                    id_funcionario = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_funcionario", x => x.id_funcionario);
                });

            migrationBuilder.CreateTable(
                name: "perfil",
                schema: "auth",
                columns: table => new
                {
                    id_perfil = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nome = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    modulo_acesso = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_perfil", x => x.id_perfil);
                });

            migrationBuilder.CreateTable(
                name: "utilizador",
                schema: "auth",
                columns: table => new
                {
                    id_utilizador = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_funcionario = table.Column<int>(type: "int", nullable: true),
                    username = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false, collation: "Latin1_General_100_CI_AI"),
                    password_hash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    id_perfil = table.Column<int>(type: "int", nullable: false),
                    activo = table.Column<bool>(type: "bit", nullable: false),
                    ultimo_login = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_utilizador", x => x.id_utilizador);
                    table.ForeignKey(
                        name: "FK_utilizador_funcionario_id_funcionario",
                        column: x => x.id_funcionario,
                        principalSchema: "rh",
                        principalTable: "funcionario",
                        principalColumn: "id_funcionario");
                    table.ForeignKey(
                        name: "FK_utilizador_perfil_id_perfil",
                        column: x => x.id_perfil,
                        principalSchema: "auth",
                        principalTable: "perfil",
                        principalColumn: "id_perfil");
                });

            migrationBuilder.CreateIndex(
                name: "IX_funcionario_email",
                schema: "rh",
                table: "funcionario",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_perfil_nome",
                schema: "auth",
                table: "perfil",
                column: "nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_utilizador_id_funcionario",
                schema: "auth",
                table: "utilizador",
                column: "id_funcionario");

            migrationBuilder.CreateIndex(
                name: "IX_utilizador_id_perfil",
                schema: "auth",
                table: "utilizador",
                column: "id_perfil");

            migrationBuilder.CreateIndex(
                name: "IX_utilizador_username",
                schema: "auth",
                table: "utilizador",
                column: "username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "utilizador",
                schema: "auth");

            migrationBuilder.DropTable(
                name: "funcionario",
                schema: "rh");

            migrationBuilder.DropTable(
                name: "perfil",
                schema: "auth");
        }
    }
}
