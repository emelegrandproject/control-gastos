using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControlGastos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarCamposRemanenteYDescuentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Bancos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LogoUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bancos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Companias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NombreCorto = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RFC = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    Actividad = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Companias", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CorreosAdministrativos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Correo = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CorreosAdministrativos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TipoDeGasto",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TipoDeGasto", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Marcas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompaniaId = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NombreCorto = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RFC = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RequiereSegundaAprobacion = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Marcas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Marcas_Companias_CompaniaId",
                        column: x => x.CompaniaId,
                        principalTable: "Companias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CatalogoProductosSAT",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClaveProductoServicio = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TipoDeGastoId = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogoProductosSAT", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CatalogoProductosSAT_TipoDeGasto_TipoDeGastoId",
                        column: x => x.TipoDeGastoId,
                        principalTable: "TipoDeGasto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Proyectos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MarcaId = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Notificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Proyectos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Proyectos_Marcas_MarcaId",
                        column: x => x.MarcaId,
                        principalTable: "Marcas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AprobadorMarcas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    MarcaId = table.Column<int>(type: "int", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AprobadorMarcas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AprobadorMarcas_Marcas_MarcaId",
                        column: x => x.MarcaId,
                        principalTable: "Marcas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AsignacionesMarca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    MarcaId = table.Column<int>(type: "int", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AsignacionesMarca", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AsignacionesMarca_Marcas_MarcaId",
                        column: x => x.MarcaId,
                        principalTable: "Marcas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CatalogoGastoTrabajador",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    TipoDeGastoId = table.Column<int>(type: "int", nullable: false),
                    ProyectoId = table.Column<int>(type: "int", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogoGastoTrabajador", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CatalogoGastoTrabajador_Proyectos_ProyectoId",
                        column: x => x.ProyectoId,
                        principalTable: "Proyectos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CatalogoGastoTrabajador_TipoDeGasto_TipoDeGastoId",
                        column: x => x.TipoDeGastoId,
                        principalTable: "TipoDeGasto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CentrosCosto",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    MarcaId = table.Column<int>(type: "int", nullable: false),
                    ProyectoId = table.Column<int>(type: "int", nullable: true),
                    PresupuestoTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TipoCiclo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FechaInicioCiclo = table.Column<DateOnly>(type: "date", nullable: true),
                    FechaFinCiclo = table.Column<DateOnly>(type: "date", nullable: true),
                    ResponsableUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CentrosCosto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CentrosCosto_Marcas_MarcaId",
                        column: x => x.MarcaId,
                        principalTable: "Marcas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CentrosCosto_Proyectos_ProyectoId",
                        column: x => x.ProyectoId,
                        principalTable: "Proyectos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NombreCompleto = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CorreoCorporativo = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RolId = table.Column<int>(type: "int", nullable: false),
                    CompaniaId = table.Column<int>(type: "int", nullable: false),
                    MarcaId = table.Column<int>(type: "int", nullable: false),
                    ProyectoId = table.Column<int>(type: "int", nullable: false),
                    PresupuestoMensual = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    CuotaIndividual = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    BancoId = table.Column<int>(type: "int", nullable: false),
                    NumeroCuenta = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ClabeInterbancaria = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NumeroTarjeta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    Ausente = table.Column<bool>(type: "bit", nullable: false),
                    JobCandidateId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Usuarios_Bancos_BancoId",
                        column: x => x.BancoId,
                        principalTable: "Bancos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Usuarios_CentrosCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentrosCosto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Usuarios_Companias_CompaniaId",
                        column: x => x.CompaniaId,
                        principalTable: "Companias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Usuarios_Marcas_MarcaId",
                        column: x => x.MarcaId,
                        principalTable: "Marcas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Usuarios_Proyectos_ProyectoId",
                        column: x => x.ProyectoId,
                        principalTable: "Proyectos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Usuarios_Roles_RolId",
                        column: x => x.RolId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CodigosRecuperacionPassword",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FechaExpiracion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Usado = table.Column<bool>(type: "bit", nullable: false),
                    FechaUso = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodigosRecuperacionPassword", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CodigosRecuperacionPassword_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Transacciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TipoTransaccion = table.Column<byte>(type: "tinyint", nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    CentroCostoId = table.Column<int>(type: "int", nullable: false),
                    MontoSolicitado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    MontoAprobado = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    MontoDepositado = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    MontoComprobado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TipoDiferenciaComprobacion = table.Column<byte>(type: "tinyint", nullable: true),
                    MontoDiferencia = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    MontoExcedente = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ExcedePresupuesto = table.Column<bool>(type: "bit", nullable: false),
                    RequiereAprobacionEjecutivo = table.Column<bool>(type: "bit", nullable: false),
                    Justificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    JustificacionEditar = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TransaccionOrigenId = table.Column<int>(type: "int", nullable: true),
                    AprobadoPorCoordinadorId = table.Column<int>(type: "int", nullable: true),
                    FechaAprobacionCoordinador = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AprobadoPorEjecutivoId = table.Column<int>(type: "int", nullable: true),
                    FechaAprobacionEjecutivo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RechazadoPorId = table.Column<int>(type: "int", nullable: true),
                    FechaRechazo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MotivoRechazo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PermiteEditarYReenviar = table.Column<bool>(type: "bit", nullable: true),
                    FechaDeposito = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FechaComprobacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FechaCierre = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaActualizacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Transacciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Transacciones_CentrosCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentrosCosto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Transacciones_Transacciones_TransaccionOrigenId",
                        column: x => x.TransaccionOrigenId,
                        principalTable: "Transacciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Transacciones_Usuarios_AprobadoPorCoordinadorId",
                        column: x => x.AprobadoPorCoordinadorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Transacciones_Usuarios_AprobadoPorEjecutivoId",
                        column: x => x.AprobadoPorEjecutivoId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Transacciones_Usuarios_RechazadoPorId",
                        column: x => x.RechazadoPorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Transacciones_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransaccionComprobantes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransaccionId = table.Column<int>(type: "int", nullable: false),
                    TipoComprobante = table.Column<byte>(type: "tinyint", nullable: false),
                    RutaArchivoXml = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RutaArchivoPdf = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Uuid = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RfcEmisor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NombreEmisor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RfcReceptor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NombreReceptor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaveProductoServicio = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Total = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TotalImpuestosTrasladados = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ImporteIva = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TasaIva = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TipoGastoId = table.Column<int>(type: "int", nullable: true),
                    CatalogoProductosSatId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransaccionComprobantes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransaccionComprobantes_CatalogoProductosSAT_CatalogoProductosSatId",
                        column: x => x.CatalogoProductosSatId,
                        principalTable: "CatalogoProductosSAT",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransaccionComprobantes_TipoDeGasto_TipoGastoId",
                        column: x => x.TipoGastoId,
                        principalTable: "TipoDeGasto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransaccionComprobantes_Transacciones_TransaccionId",
                        column: x => x.TransaccionId,
                        principalTable: "Transacciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TransaccionDescuentos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransaccionId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    MontoDescuento = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DescuentoAplicado = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Reactivado = table.Column<bool>(type: "bit", nullable: false),
                    ComentarioReactivacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaGeneracion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransaccionDescuentos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransaccionDescuentos_Transacciones_TransaccionId",
                        column: x => x.TransaccionId,
                        principalTable: "Transacciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TransaccionDescuentos_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransaccionHistorial",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransaccionId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    TipoEvento = table.Column<byte>(type: "tinyint", nullable: false),
                    Detalle = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaEvento = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransaccionHistorial", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransaccionHistorial_Transacciones_TransaccionId",
                        column: x => x.TransaccionId,
                        principalTable: "Transacciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TransaccionHistorial_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AprobadorMarcas_MarcaId",
                table: "AprobadorMarcas",
                column: "MarcaId");

            migrationBuilder.CreateIndex(
                name: "IX_AprobadorMarcas_UsuarioId_MarcaId",
                table: "AprobadorMarcas",
                columns: new[] { "UsuarioId", "MarcaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AsignacionesMarca_MarcaId",
                table: "AsignacionesMarca",
                column: "MarcaId");

            migrationBuilder.CreateIndex(
                name: "IX_AsignacionesMarca_UsuarioId_MarcaId",
                table: "AsignacionesMarca",
                columns: new[] { "UsuarioId", "MarcaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bancos_Nombre",
                table: "Bancos",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoGastoTrabajador_ProyectoId",
                table: "CatalogoGastoTrabajador",
                column: "ProyectoId");

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoGastoTrabajador_TipoDeGastoId",
                table: "CatalogoGastoTrabajador",
                column: "TipoDeGastoId");

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoGastoTrabajador_UsuarioId_TipoDeGastoId",
                table: "CatalogoGastoTrabajador",
                columns: new[] { "UsuarioId", "TipoDeGastoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoProductosSAT_ClaveProductoServicio_TipoDeGastoId",
                table: "CatalogoProductosSAT",
                columns: new[] { "ClaveProductoServicio", "TipoDeGastoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoProductosSAT_TipoDeGastoId",
                table: "CatalogoProductosSAT",
                column: "TipoDeGastoId");

            migrationBuilder.CreateIndex(
                name: "IX_CentrosCosto_Codigo",
                table: "CentrosCosto",
                column: "Codigo",
                unique: true,
                filter: "[Codigo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CentrosCosto_MarcaId",
                table: "CentrosCosto",
                column: "MarcaId");

            migrationBuilder.CreateIndex(
                name: "IX_CentrosCosto_Nombre_MarcaId",
                table: "CentrosCosto",
                columns: new[] { "Nombre", "MarcaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CentrosCosto_ProyectoId",
                table: "CentrosCosto",
                column: "ProyectoId");

            migrationBuilder.CreateIndex(
                name: "IX_CentrosCosto_ResponsableUsuarioId",
                table: "CentrosCosto",
                column: "ResponsableUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_CodigosRecuperacionPassword_UsuarioId",
                table: "CodigosRecuperacionPassword",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Companias_RFC",
                table: "Companias",
                column: "RFC",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CorreosAdministrativos_Correo",
                table: "CorreosAdministrativos",
                column: "Correo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Marcas_CompaniaId",
                table: "Marcas",
                column: "CompaniaId");

            migrationBuilder.CreateIndex(
                name: "IX_Marcas_RFC",
                table: "Marcas",
                column: "RFC",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Proyectos_MarcaId",
                table: "Proyectos",
                column: "MarcaId");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_Nombre",
                table: "Roles",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TipoDeGasto_Nombre",
                table: "TipoDeGasto",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransaccionComprobantes_CatalogoProductosSatId",
                table: "TransaccionComprobantes",
                column: "CatalogoProductosSatId");

            migrationBuilder.CreateIndex(
                name: "IX_TransaccionComprobantes_TipoGastoId",
                table: "TransaccionComprobantes",
                column: "TipoGastoId");

            migrationBuilder.CreateIndex(
                name: "IX_TransaccionComprobantes_TransaccionId",
                table: "TransaccionComprobantes",
                column: "TransaccionId");

            migrationBuilder.CreateIndex(
                name: "IX_TransaccionComprobantes_Uuid",
                table: "TransaccionComprobantes",
                column: "Uuid",
                unique: true,
                filter: "[Uuid] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TransaccionDescuentos_TransaccionId",
                table: "TransaccionDescuentos",
                column: "TransaccionId");

            migrationBuilder.CreateIndex(
                name: "IX_TransaccionDescuentos_UsuarioId",
                table: "TransaccionDescuentos",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Transacciones_AprobadoPorCoordinadorId",
                table: "Transacciones",
                column: "AprobadoPorCoordinadorId");

            migrationBuilder.CreateIndex(
                name: "IX_Transacciones_AprobadoPorEjecutivoId",
                table: "Transacciones",
                column: "AprobadoPorEjecutivoId");

            migrationBuilder.CreateIndex(
                name: "IX_Transacciones_CentroCostoId",
                table: "Transacciones",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_Transacciones_RechazadoPorId",
                table: "Transacciones",
                column: "RechazadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_Transacciones_TransaccionOrigenId",
                table: "Transacciones",
                column: "TransaccionOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_Transacciones_UsuarioId",
                table: "Transacciones",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_TransaccionHistorial_TransaccionId",
                table: "TransaccionHistorial",
                column: "TransaccionId");

            migrationBuilder.CreateIndex(
                name: "IX_TransaccionHistorial_UsuarioId",
                table: "TransaccionHistorial",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_BancoId",
                table: "Usuarios",
                column: "BancoId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_CentroCostoId",
                table: "Usuarios",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_CompaniaId",
                table: "Usuarios",
                column: "CompaniaId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_CorreoCorporativo",
                table: "Usuarios",
                column: "CorreoCorporativo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_MarcaId",
                table: "Usuarios",
                column: "MarcaId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_ProyectoId",
                table: "Usuarios",
                column: "ProyectoId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_RolId",
                table: "Usuarios",
                column: "RolId");

            migrationBuilder.AddForeignKey(
                name: "FK_AprobadorMarcas_Usuarios_UsuarioId",
                table: "AprobadorMarcas",
                column: "UsuarioId",
                principalTable: "Usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AsignacionesMarca_Usuarios_UsuarioId",
                table: "AsignacionesMarca",
                column: "UsuarioId",
                principalTable: "Usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CatalogoGastoTrabajador_Usuarios_UsuarioId",
                table: "CatalogoGastoTrabajador",
                column: "UsuarioId",
                principalTable: "Usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CentrosCosto_Usuarios_ResponsableUsuarioId",
                table: "CentrosCosto",
                column: "ResponsableUsuarioId",
                principalTable: "Usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CentrosCosto_Marcas_MarcaId",
                table: "CentrosCosto");

            migrationBuilder.DropForeignKey(
                name: "FK_Proyectos_Marcas_MarcaId",
                table: "Proyectos");

            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Marcas_MarcaId",
                table: "Usuarios");

            migrationBuilder.DropForeignKey(
                name: "FK_CentrosCosto_Usuarios_ResponsableUsuarioId",
                table: "CentrosCosto");

            migrationBuilder.DropTable(
                name: "AprobadorMarcas");

            migrationBuilder.DropTable(
                name: "AsignacionesMarca");

            migrationBuilder.DropTable(
                name: "CatalogoGastoTrabajador");

            migrationBuilder.DropTable(
                name: "CodigosRecuperacionPassword");

            migrationBuilder.DropTable(
                name: "CorreosAdministrativos");

            migrationBuilder.DropTable(
                name: "TransaccionComprobantes");

            migrationBuilder.DropTable(
                name: "TransaccionDescuentos");

            migrationBuilder.DropTable(
                name: "TransaccionHistorial");

            migrationBuilder.DropTable(
                name: "CatalogoProductosSAT");

            migrationBuilder.DropTable(
                name: "Transacciones");

            migrationBuilder.DropTable(
                name: "TipoDeGasto");

            migrationBuilder.DropTable(
                name: "Marcas");

            migrationBuilder.DropTable(
                name: "Usuarios");

            migrationBuilder.DropTable(
                name: "Bancos");

            migrationBuilder.DropTable(
                name: "CentrosCosto");

            migrationBuilder.DropTable(
                name: "Companias");

            migrationBuilder.DropTable(
                name: "Roles");

            migrationBuilder.DropTable(
                name: "Proyectos");
        }
    }
}
