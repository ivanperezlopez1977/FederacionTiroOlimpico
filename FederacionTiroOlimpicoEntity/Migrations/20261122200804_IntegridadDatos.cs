using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FederacionTiroOlimpicoEntity.Migrations
{
    /// <inheritdoc />
    public partial class IntegridadDatos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Lo primero: MySQL no deshace el DDL, y si hay usuarios repetidos debe fallar sin cambiar nada
            migrationBuilder.CreateIndex(
                name: "IX_Integrantes_Usuario",
                table: "Integrantes",
                column: "Usuario",
                unique: true);

            migrationBuilder.DropForeignKey(
                name: "FK_Tiradas_Competiciones_CompeticionId",
                table: "Tiradas");

            migrationBuilder.DropForeignKey(
                name: "FK_Tiradas_Deportistas_DeportistaId",
                table: "Tiradas");

            migrationBuilder.AddForeignKey(
                name: "FK_Tiradas_Competiciones_CompeticionId",
                table: "Tiradas",
                column: "CompeticionId",
                principalTable: "Competiciones",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Tiradas_Deportistas_DeportistaId",
                table: "Tiradas",
                column: "DeportistaId",
                principalTable: "Deportistas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tiradas_Competiciones_CompeticionId",
                table: "Tiradas");

            migrationBuilder.DropForeignKey(
                name: "FK_Tiradas_Deportistas_DeportistaId",
                table: "Tiradas");

            migrationBuilder.DropIndex(
                name: "IX_Integrantes_Usuario",
                table: "Integrantes");

            migrationBuilder.AddForeignKey(
                name: "FK_Tiradas_Competiciones_CompeticionId",
                table: "Tiradas",
                column: "CompeticionId",
                principalTable: "Competiciones",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Tiradas_Deportistas_DeportistaId",
                table: "Tiradas",
                column: "DeportistaId",
                principalTable: "Deportistas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
