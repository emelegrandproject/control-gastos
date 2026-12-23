// ============================================================
// ARCHIVO NUEVO — crear en:
// ControlGastos.Api/Controllers/ReportesController.cs
// (misma carpeta donde ya está TransaccionesController.cs)
// ============================================================
// Módulo 5 — Reportes y dashboard (19 dic 2026). Entrega 1 de 2: los 3
// endpoints de solo lectura. La exportación (.xlsx/.pdf) llega en la
// siguiente entrega, una vez que confirmes que estos números cuadran.
//
// Acceso: Administrador, Finanzas (ven todo, o filtran por marcaId si
// mandan uno) y Aprobador Coordinador/Ejecutivo (se acotan siempre a su
// propia marca — mismo patrón EXACTO que ConstruirFiltro en
// TransaccionesController, para que "lo que ve en Reportes" nunca se
// desalinee de "lo que ve en Transacciones").
// ============================================================

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ControlGastos.Application.Abstractions;
using ControlGastos.Application.DTOs;
using ControlGastos.Infrastructure.Persistence;

namespace ControlGastos.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrador,Finanzas,Aprobador Coordinador,Aprobador Ejecutivo")]
public class ReportesController : ControllerBase
{
    private readonly IReporteService _reporteService;
    // Inyectado solo para resolver el nombre de la marca en la fila de
    // resumen de los exports (acordado 19 dic 2026) — el service trabaja
    // por Id, no conoce nombres de catálogo.
    private readonly ControlGastosDbContext _dbContext;

    public ReportesController(IReporteService reporteService, ControlGastosDbContext dbContext)
    {
        _reporteService = reporteService;
        _dbContext = dbContext;
    }

    // Mismo patrón de claims que TransaccionesController.
    private string RolActual =>
        User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    private int? MarcaIdActual =>
        int.TryParse(User.FindFirstValue("marcaId"), out var marcaId) ? marcaId : null;

    // Mismo patrón que ConstruirFiltro en TransaccionesController: un
    // Aprobador (Coordinador o Ejecutivo) siempre se acota a su propia
    // marca, sin importar qué marcaId mande por query. Administrador y
    // Finanzas ven todo si no mandan marcaId, y pueden filtrar libremente.
    // 20 dic 2026: se agregaron 2 parámetros opcionales, estado/usuarioId,
    // para los filtros nuevos de la pestaña Centros de Costo. No cambian el
    // acotamiento por rol de arriba, solo se pasan tal cual al FiltroReporte.
    private FiltroReporte ConstruirFiltroReporte(
        int? marcaId, int? mes, int? anio, DateTimeOffset? fechaDesde, DateTimeOffset? fechaHasta,
        int? estado = null, int? usuarioId = null)
    {
        var marcaFiltro = marcaId;
        if (RolActual is "Aprobador Coordinador" or "Aprobador Ejecutivo")
        {
            marcaFiltro = MarcaIdActual;
        }

        return new FiltroReporte
        {
            MarcaId = marcaFiltro,
            Mes = mes,
            Anio = anio,
            FechaDesde = fechaDesde,
            FechaHasta = fechaHasta,
            Estado = estado,
            UsuarioId = usuarioId
        };
    }

    [HttpGet("resumen-centros-costo")]
    public async Task<ActionResult<IReadOnlyList<ResumenCentroCostoResponse>>> ResumenCentrosCosto(
        [FromQuery] int? marcaId, [FromQuery] int? mes, [FromQuery] int? anio,
        [FromQuery] DateTimeOffset? fechaDesde, [FromQuery] DateTimeOffset? fechaHasta,
        [FromQuery] int? estado, [FromQuery] int? usuarioId)
    {
        var filtro = ConstruirFiltroReporte(marcaId, mes, anio, fechaDesde, fechaHasta, estado, usuarioId);
        return Ok(await _reporteService.ObtenerResumenCentrosCostoAsync(filtro));
    }

    [HttpGet("resumen-usuarios")]
    public async Task<ActionResult<IReadOnlyList<ResumenUsuarioResponse>>> ResumenUsuarios(
        [FromQuery] int? marcaId, [FromQuery] int? mes, [FromQuery] int? anio,
        [FromQuery] DateTimeOffset? fechaDesde, [FromQuery] DateTimeOffset? fechaHasta,
        [FromQuery] int? estado, [FromQuery] int? usuarioId)
    {
        var filtro = ConstruirFiltroReporte(marcaId, mes, anio, fechaDesde, fechaHasta, estado, usuarioId);
        return Ok(await _reporteService.ObtenerResumenUsuariosAsync(filtro));
    }

    [HttpGet("dashboard-estatus")]
    public async Task<ActionResult<DashboardEstatusResponse>> DashboardEstatus(
        [FromQuery] int? marcaId, [FromQuery] int? mes, [FromQuery] int? anio,
        [FromQuery] DateTimeOffset? fechaDesde, [FromQuery] DateTimeOffset? fechaHasta)
    {
        var filtro = ConstruirFiltroReporte(marcaId, mes, anio, fechaDesde, fechaHasta);
        return Ok(await _reporteService.ObtenerDashboardEstatusAsync(filtro));
    }

    // 20 dic 2026: opciones de filtro en cascada (Estatus/Usuario/Marca)
    // para la pestaña Centros de Costo — mismo patrón que
    // /transacciones/opciones-filtro. No recibe estado/usuarioId como
    // "ya elegidos a aplicar sobre sí mismos": el service ya ignora la
    // propia dimensión al calcular las opciones de esa dimensión.
    [HttpGet("opciones-filtro")]
    public async Task<ActionResult<OpcionesFiltroReporteResponse>> OpcionesFiltro(
        [FromQuery] int? marcaId, [FromQuery] int? mes, [FromQuery] int? anio,
        [FromQuery] DateTimeOffset? fechaDesde, [FromQuery] DateTimeOffset? fechaHasta,
        [FromQuery] int? estado, [FromQuery] int? usuarioId)
    {
        var filtro = ConstruirFiltroReporte(marcaId, mes, anio, fechaDesde, fechaHasta, estado, usuarioId);
        return Ok(await _reporteService.ObtenerOpcionesFiltroAsync(filtro));
    }

    // 20 dic 2026: datos del Sankey de 1 nivel (Total -> 11 ramas de
    // Estatus) para la pestaña Dashboard. Solo admite marcaId/periodo —
    // no tiene sentido acotar por estado el propio dashboard de estados.
    [HttpGet("sankey-estatus")]
    public async Task<ActionResult<SankeyEstatusResponse>> SankeyEstatus(
        [FromQuery] int? marcaId, [FromQuery] int? mes, [FromQuery] int? anio,
        [FromQuery] DateTimeOffset? fechaDesde, [FromQuery] DateTimeOffset? fechaHasta,
        [FromQuery] int? usuarioId)
    {
        var filtro = ConstruirFiltroReporte(marcaId, mes, anio, fechaDesde, fechaHasta, null, usuarioId);
        return Ok(await _reporteService.ObtenerSankeyEstatusAsync(filtro));
    }

    // ===== Exportación a Excel (.xlsx) — entrega 2, 19 dic 2026 =====
    // Mismo content-type en los 3 (formato de Excel moderno .xlsx). El
    // nombre de archivo incluye la fecha de generación para que varias
    // descargas del mismo reporte no se sobreescriban entre sí en la
    // carpeta de Descargas del usuario.
    private const string ContentTypeXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    // Resuelve el texto de marca para la fila de resumen del export
    // (acordado 19 dic 2026): "Todas" si no hay marcaId en el filtro
    // resultante (Administrador/Finanzas sin filtrar), o el nombre real si
    // sí hay una (ya sea porque el Aprobador se acotó a la suya, o porque
    // Administrador/Finanzas sí filtró por una marca).
    private async Task<string> ResolverNombreMarcaAsync(FiltroReporte filtro)
    {
        if (!filtro.MarcaId.HasValue)
        {
            return "Todas";
        }

        var marca = await _dbContext.Marcas
            .Where(m => m.Id == filtro.MarcaId.Value)
            .Select(m => m.Nombre)
            .FirstOrDefaultAsync();

        return marca ?? "Todas";
    }

    [HttpGet("resumen-centros-costo/exportar")]
    public async Task<IActionResult> ExportarResumenCentrosCosto(
        [FromQuery] int? marcaId, [FromQuery] int? mes, [FromQuery] int? anio,
        [FromQuery] DateTimeOffset? fechaDesde, [FromQuery] DateTimeOffset? fechaHasta)
    {
        var filtro = ConstruirFiltroReporte(marcaId, mes, anio, fechaDesde, fechaHasta);
        var nombreMarca = await ResolverNombreMarcaAsync(filtro);
        var archivo = await _reporteService.ExportarResumenCentrosCostoAsync(filtro, nombreMarca);
        return File(archivo, ContentTypeXlsx, $"resumen-centros-costo-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    [HttpGet("resumen-usuarios/exportar")]
    public async Task<IActionResult> ExportarResumenUsuarios(
        [FromQuery] int? marcaId, [FromQuery] int? mes, [FromQuery] int? anio,
        [FromQuery] DateTimeOffset? fechaDesde, [FromQuery] DateTimeOffset? fechaHasta)
    {
        var filtro = ConstruirFiltroReporte(marcaId, mes, anio, fechaDesde, fechaHasta);
        var nombreMarca = await ResolverNombreMarcaAsync(filtro);
        var archivo = await _reporteService.ExportarResumenUsuariosAsync(filtro, nombreMarca);
        return File(archivo, ContentTypeXlsx, $"resumen-usuarios-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    [HttpGet("transacciones/exportar")]
    public async Task<IActionResult> ExportarDetalleTransacciones(
        [FromQuery] int? marcaId, [FromQuery] int? mes, [FromQuery] int? anio,
        [FromQuery] DateTimeOffset? fechaDesde, [FromQuery] DateTimeOffset? fechaHasta)
    {
        var filtro = ConstruirFiltroReporte(marcaId, mes, anio, fechaDesde, fechaHasta);
        var nombreMarca = await ResolverNombreMarcaAsync(filtro);
        var archivo = await _reporteService.ExportarDetalleTransaccionesAsync(filtro, nombreMarca);
        return File(archivo, ContentTypeXlsx, $"detalle-transacciones-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }
}
