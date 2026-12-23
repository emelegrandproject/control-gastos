using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControlGastos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarSolicitudReactivacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ComentarioRechazoReactivacion",
                table: "TransaccionDescuentos",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ComentarioSolicitudReactivacion",
                table: "TransaccionDescuentos",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FechaRespuestaReactivacion",
                table: "TransaccionDescuentos",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FechaSolicitudReactivacion",
                table: "TransaccionDescuentos",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ReactivacionSolicitada",
                table: "TransaccionDescuentos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "RespondidoPorUsuarioId",
                table: "TransaccionDescuentos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SolicitadoPorUsuarioId",
                table: "TransaccionDescuentos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SolicitudAceptada",
                table: "TransaccionDescuentos",
                type: "bit",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransaccionDescuentos_RespondidoPorUsuarioId",
                table: "TransaccionDescuentos",
                column: "RespondidoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_TransaccionDescuentos_SolicitadoPorUsuarioId",
                table: "TransaccionDescuentos",
                column: "SolicitadoPorUsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_TransaccionDescuentos_Usuarios_RespondidoPorUsuarioId",
                table: "TransaccionDescuentos",
                column: "RespondidoPorUsuarioId",
                principalTable: "Usuarios",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_TransaccionDescuentos_Usuarios_SolicitadoPorUsuarioId",
                table: "TransaccionDescuentos",
                column: "SolicitadoPorUsuarioId",
                principalTable: "Usuarios",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TransaccionDescuentos_Usuarios_RespondidoPorUsuarioId",
                table: "TransaccionDescuentos");

            migrationBuilder.DropForeignKey(
                name: "FK_TransaccionDescuentos_Usuarios_SolicitadoPorUsuarioId",
                table: "TransaccionDescuentos");

            migrationBuilder.DropIndex(
                name: "IX_TransaccionDescuentos_RespondidoPorUsuarioId",
                table: "TransaccionDescuentos");

            migrationBuilder.DropIndex(
                name: "IX_TransaccionDescuentos_SolicitadoPorUsuarioId",
                table: "TransaccionDescuentos");

            migrationBuilder.DropColumn(
                name: "ComentarioRechazoReactivacion",
                table: "TransaccionDescuentos");

            migrationBuilder.DropColumn(
                name: "ComentarioSolicitudReactivacion",
                table: "TransaccionDescuentos");

            migrationBuilder.DropColumn(
                name: "FechaRespuestaReactivacion",
                table: "TransaccionDescuentos");

            migrationBuilder.DropColumn(
                name: "FechaSolicitudReactivacion",
                table: "TransaccionDescuentos");

            migrationBuilder.DropColumn(
                name: "ReactivacionSolicitada",
                table: "TransaccionDescuentos");

            migrationBuilder.DropColumn(
                name: "RespondidoPorUsuarioId",
                table: "TransaccionDescuentos");

            migrationBuilder.DropColumn(
                name: "SolicitadoPorUsuarioId",
                table: "TransaccionDescuentos");

            migrationBuilder.DropColumn(
                name: "SolicitudAceptada",
                table: "TransaccionDescuentos");
        }
    }
}
