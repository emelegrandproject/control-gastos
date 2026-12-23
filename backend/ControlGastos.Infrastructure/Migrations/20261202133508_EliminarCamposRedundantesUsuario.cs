// ============================================================
// REEMPLAZA: ControlGastos.Infrastructure/Migrations/20261202133508_EliminarCamposRedundantesUsuario.cs
// ============================================================
// Correcciones (2 dic 2026):
// 1) Los nombres de FK que EF Core generó por convención
//    (FK_Usuarios_Companias_CompaniaId, FK_Usuarios_Marcas_MarcaId) no
//    coinciden con los nombres reales en la base de datos
//    (FK_Usuarios_Companias, FK_Usuarios_Marcas, sin el sufijo de
//    columna). Se corrigieron los 4 "name:" de FK (Up y Down).
// 2) Se quitó el DropIndex/CreateIndex de "IX_Usuarios_CompaniaId":
//    se confirmó con sys.indexes que ese índice NUNCA existió en la
//    base (CompaniaId no tenía ningún índice propio, solo participaba
//    en UQ_Usuarios_Id_ProyectoId, que no se toca). El DropIndex
//    truena con "Cannot drop the index... because it does not exist".
// Nada más se modificó: misma lógica de columnas, tipos y valores por
// defecto que generó el scaffold original.
// ============================================================

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControlGastos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EliminarCamposRedundantesUsuario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Companias",
                table: "Usuarios");

            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Marcas",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "CompaniaId",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "PresupuestoMensual",
                table: "Usuarios");

            migrationBuilder.AlterColumn<int>(
                name: "MarcaId",
                table: "Usuarios",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Marcas",
                table: "Usuarios",
                column: "MarcaId",
                principalTable: "Marcas",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Marcas",
                table: "Usuarios");

            migrationBuilder.AlterColumn<int>(
                name: "MarcaId",
                table: "Usuarios",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CompaniaId",
                table: "Usuarios",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "PresupuestoMensual",
                table: "Usuarios",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Companias",
                table: "Usuarios",
                column: "CompaniaId",
                principalTable: "Companias",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Marcas",
                table: "Usuarios",
                column: "MarcaId",
                principalTable: "Marcas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
