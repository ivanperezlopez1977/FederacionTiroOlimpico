using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FederacionTiroOlimpicoEntity.Migrations
{
    /// <inheritdoc />
    public partial class Actualizacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Arbitros_Integrantes_IntegranteId",
                table: "Arbitros");

            migrationBuilder.DropForeignKey(
                name: "FK_Deportistas_Integrantes_IntegranteId",
                table: "Deportistas");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "Integrantes",
                type: "varchar(200)",
                unicode: false,
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddForeignKey(
                name: "FK_Arbitros_Integrantes_IntegranteId",
                table: "Arbitros",
                column: "IntegranteId",
                principalTable: "Integrantes",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Deportistas_Integrantes_IntegranteId",
                table: "Deportistas",
                column: "IntegranteId",
                principalTable: "Integrantes",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Arbitros_Integrantes_IntegranteId",
                table: "Arbitros");

            migrationBuilder.DropForeignKey(
                name: "FK_Deportistas_Integrantes_IntegranteId",
                table: "Deportistas");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "Integrantes",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "varchar(200)",
                oldUnicode: false,
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Arbitros_Integrantes_IntegranteId",
                table: "Arbitros",
                column: "IntegranteId",
                principalTable: "Integrantes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Deportistas_Integrantes_IntegranteId",
                table: "Deportistas",
                column: "IntegranteId",
                principalTable: "Integrantes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
