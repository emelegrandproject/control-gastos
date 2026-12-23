// ============================================================
// ARCHIVO NUEVO — crear en:
// ControlGastos.Application/Abstractions/IReporteService.cs
// (misma carpeta donde ya está ITransaccionService.cs)
// ============================================================
// Módulo 5 — Reportes y dashboard (19 dic 2026). Entrega 1 de 2: solo los
// 3 reportes de lectura; los métodos de exportación (.xlsx/.pdf) llegan
// en la siguiente entrega.
// ============================================================

using ControlGastos.Application.DTOs;

namespace ControlGastos.Application.Abstractions;

public interface IReporteService
{
    Task<IReadOnlyList<ResumenCentroCostoResponse>> ObtenerResumenCentrosCostoAsync(FiltroReporte filtro);
    Task<IReadOnlyList<ResumenUsuarioResponse>> ObtenerResumenUsuariosAsync(FiltroReporte filtro);
    Task<DashboardEstatusResponse> ObtenerDashboardEstatusAsync(FiltroReporte filtro);

    // NUEVO (20 dic 2026): opciones de filtro en cascada (Estatus/Usuario/
    // Marca) para la pestaña Centros de Costo, mismo patrón que
    // ObtenerOpcionesFiltroAsync en ITransaccionService.
    Task<OpcionesFiltroReporteResponse> ObtenerOpcionesFiltroAsync(FiltroReporte filtro);

    // NUEVO (20 dic 2026): diagrama Sankey de 1 nivel (Total -> 11 ramas de
    // Estatus) para la pestaña Dashboard.
    Task<SankeyEstatusResponse> ObtenerSankeyEstatusAsync(FiltroReporte filtro);

    // ===== Exportación a Excel (.xlsx) — entrega 2, 19 dic 2026 =====
    // Cada uno regresa los bytes del archivo ya armado (ClosedXML),
    // listos para ControlGastosController File(...). Reutilizan
    // internamente los mismos 3 métodos de arriba (o, para el detalle, la
    // misma query base de ConstruirQueryPeriodo) para que el Excel nunca
    // pueda desalinearse de lo que ya se ve en pantalla.
    //
    // nombreMarca: texto ya resuelto por el controller ("Todas" o el
    // nombre real de la marca) para la fila de resumen de filtro al final
    // del archivo (acordado 19 dic 2026) — el service no conoce el
    // catálogo de marcas por nombre, solo por Id.
    Task<byte[]> ExportarResumenCentrosCostoAsync(FiltroReporte filtro, string nombreMarca);
    Task<byte[]> ExportarResumenUsuariosAsync(FiltroReporte filtro, string nombreMarca);
    Task<byte[]> ExportarDetalleTransaccionesAsync(FiltroReporte filtro, string nombreMarca);
}
