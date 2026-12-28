using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MCR.API.Migrations
{
    /// <inheritdoc />
    public partial class AddRelatorioGerencialFaturamentoECorrecoes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PropostaAceiteCorrecoes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AceiteStatusId = table.Column<Guid>(type: "uuid", nullable: false),
                    PropostaId = table.Column<Guid>(type: "uuid", nullable: false),
                    ValorAnterior = table.Column<decimal>(type: "numeric", nullable: true),
                    ValorNovo = table.Column<decimal>(type: "numeric", nullable: false),
                    Justificativa = table.Column<string>(type: "text", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    DataCorrecao = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PropostaAceiteCorrecoes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PropostaAceiteCorrecoes_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RelatorioGerencialFaturamentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Ano = table.Column<int>(type: "integer", nullable: false),
                    Trimestre = table.Column<int>(type: "integer", nullable: false),
                    ValorFaturado = table.Column<decimal>(type: "numeric", nullable: false),
                    Observacao = table.Column<string>(type: "text", nullable: true),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    DataRegistro = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RelatorioGerencialFaturamentos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RelatorioGerencialFaturamentos_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_PropostaAceiteCorrecoes_UsuarioId",
                table: "PropostaAceiteCorrecoes",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_RelatorioGerencialFaturamentos_UsuarioId",
                table: "RelatorioGerencialFaturamentos",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PropostaAceiteCorrecoes");

            migrationBuilder.DropTable(
                name: "RelatorioGerencialFaturamentos");
        }
    }
}
