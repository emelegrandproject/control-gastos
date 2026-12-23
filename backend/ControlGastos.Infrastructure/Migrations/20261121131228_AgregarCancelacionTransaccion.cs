using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControlGastos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarCancelacionTransaccion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ComentarioCancelacion",
                table: "Transacciones",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FechaCancelacion",
                table: "Transacciones",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ComentarioCancelacion",
                table: "Transacciones");

            migrationBuilder.DropColumn(
                name: "FechaCancelacion",
                table: "Transacciones");
        }
    }
}
