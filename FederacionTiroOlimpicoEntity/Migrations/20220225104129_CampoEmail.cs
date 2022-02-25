using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FederacionTiroOlimpicoEntity.Migrations
{
    public partial class CampoEmail : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Arbitrajes_Arbitro_ArbitroId",
                table: "Arbitrajes");

            migrationBuilder.DropForeignKey(
                name: "FK_Arbitro_Integrantes_IntegranteId",
                table: "Arbitro");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Arbitro",
                table: "Arbitro");

            migrationBuilder.RenameTable(
                name: "Arbitro",
                newName: "Arbitros");

            migrationBuilder.RenameIndex(
                name: "IX_Arbitro_IntegranteId",
                table: "Arbitros",
                newName: "IX_Arbitros_IntegranteId");

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Integrantes",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Arbitros",
                table: "Arbitros",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Arbitrajes_Arbitros_ArbitroId",
                table: "Arbitrajes",
                column: "ArbitroId",
                principalTable: "Arbitros",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Arbitros_Integrantes_IntegranteId",
                table: "Arbitros",
                column: "IntegranteId",
                principalTable: "Integrantes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Arbitrajes_Arbitros_ArbitroId",
                table: "Arbitrajes");

            migrationBuilder.DropForeignKey(
                name: "FK_Arbitros_Integrantes_IntegranteId",
                table: "Arbitros");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Arbitros",
                table: "Arbitros");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Integrantes");

            migrationBuilder.RenameTable(
                name: "Arbitros",
                newName: "Arbitro");

            migrationBuilder.RenameIndex(
                name: "IX_Arbitros_IntegranteId",
                table: "Arbitro",
                newName: "IX_Arbitro_IntegranteId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Arbitro",
                table: "Arbitro",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Arbitrajes_Arbitro_ArbitroId",
                table: "Arbitrajes",
                column: "ArbitroId",
                principalTable: "Arbitro",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Arbitro_Integrantes_IntegranteId",
                table: "Arbitro",
                column: "IntegranteId",
                principalTable: "Integrantes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
