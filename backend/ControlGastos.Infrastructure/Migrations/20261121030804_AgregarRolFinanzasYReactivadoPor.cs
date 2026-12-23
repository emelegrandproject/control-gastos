using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControlGastos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarRolFinanzasYReactivadoPor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReactivadoPorUsuarioId",
                table: "TransaccionDescuentos",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransaccionDescuentos_ReactivadoPorUsuarioId",
                table: "TransaccionDescuentos",
                column: "ReactivadoPorUsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_TransaccionDescuentos_Usuarios_ReactivadoPorUsuarioId",
                table: "TransaccionDescuentos",
                column: "ReactivadoPorUsuarioId",
                principalTable: "Usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TransaccionDescuentos_Usuarios_ReactivadoPorUsuarioId",
                table: "TransaccionDescuentos");

            migrationBuilder.DropIndex(
                name: "IX_TransaccionDescuentos_ReactivadoPorUsuarioId",
                table: "TransaccionDescuentos");

            migrationBuilder.DropColumn(
                name: "ReactivadoPorUsuarioId",
                table: "TransaccionDescuentos");
        }
    }
}
