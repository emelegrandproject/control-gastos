// ============================================================
// ARCHIVO NUEVO — crear en:
// ControlGastos.Application/DTOs/ReportesRequests.cs
// (misma carpeta donde ya están TransaccionesRequests.cs, etc.)
// Ajusta el namespace si tu carpeta de DTOs usa otro.
// ============================================================
// Módulo 5 — Reportes y dashboard (19 dic 2026).
//
// Entrega 1 de 2: los 3 endpoints de SOLO LECTURA (sin exportación
// todavía — eso llega en la siguiente entrega una vez que confirmes que
// los números cuadran). No se agrega ninguna tabla ni migración: todo se
// calcula en tiempo real sobre Transacciones/Usuarios/CentrosCosto, igual
// que ya hace ObtenerResumenMensualAsync en TransaccionService.
// ============================================================

namespace ControlGastos.Application.DTOs;

// Filtro común a los 3 reportes. Mismo patrón que ListarTransaccionesFiltro:
// marcaId se ignora/fuerza por rol en el controller (ConstruirFiltroReporte),
// igual que ya hace ConstruirFiltro en TransaccionesController.
//
// Periodo: si se manda fechaDesde/fechaHasta, ese rango libre GANA sobre
// mes/anio (acordado 19 dic 2026). Si no se manda ninguno de los 4, el
// service usa el mes en curso por default (mismo criterio que Mi transacción).
//
// Estado/UsuarioId (20 dic 2026): nuevos filtros para la pestaña Centros
// de Costo (y el dashboard). El filtro de Estado solo ACOTA qué
// transacciones entran al cálculo de "Gastado" — sigue excluyendo siempre
// Rechazada/Cancelada por regla de negocio fija (ver ConstruirQueryPeriodo
// en ReporteService.cs); si se elige un estado específico, se suma
// únicamente ese estado.
public class FiltroReporte
{
    public int? MarcaId { get; set; }
    public int? Mes { get; set; }
    public int? Anio { get; set; }
    public DateTimeOffset? FechaDesde { get; set; }
    public DateTimeOffset? FechaHasta { get; set; }
    public int? Estado { get; set; }
    public int? UsuarioId { get; set; }
}

// ===== Reporte 1: resumen de gasto por Centro de Costo =====

public class ResumenCentroCostoResponse
{
    public int CentroCostoId { get; set; }
    public string CentroCosto { get; set; } = string.Empty;
    public int MarcaId { get; set; }
    public string Marca { get; set; } = string.Empty;
    public decimal PresupuestoTotal { get; set; }
    public decimal Gastado { get; set; }
    public decimal Saldo { get; set; }
    // Redondeado a 2 decimales en el service; 0 si PresupuestoTotal es 0
    // (evita división entre cero).
    public decimal PorcentajeUsado { get; set; }
}

// ===== Reporte 2: resumen de gasto por Usuario =====

public class ResumenUsuarioResponse
{
    public int UsuarioId { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public int MarcaId { get; set; }
    public string Marca { get; set; } = string.Empty;
    public decimal CuotaIndividual { get; set; }
    public decimal Gastado { get; set; }
    public decimal Saldo { get; set; }
}

// ===== Reporte 3: dashboard operativo por Estatus =====

public class DashboardEstatusItem
{
    public int Estado { get; set; }
    public int Cantidad { get; set; }
    public decimal MontoSolicitado { get; set; }
}

public class DashboardEstatusResponse
{
    public IReadOnlyList<DashboardEstatusItem> PorEstado { get; set; } = new List<DashboardEstatusItem>();
    public int TotalTransacciones { get; set; }
}

// ===== NUEVO (20 dic 2026): opciones de filtro en cascada para Reportes =====
// Mismo patrón EXACTO que OpcionesFiltroTransacciones/TransaccionesController:
// cada lista llega ya acotada por los OTROS filtros activos, nunca
// autorrestringida por su propio valor ya elegido.

public class OpcionEstadoReporteResponse
{
    public int Valor { get; set; }
}

public class OpcionUsuarioReporteResponse
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
}

public class OpcionMarcaReporteResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

// 20 dic 2026: el usuario pidió que Mes y Año también muestren solo lo que
// realmente existe en la base (no una lista fija de 12 meses / 3 años).
// Año sale de TODOS los años distintos que tienen transacciones (sin
// acotar por el propio Mes elegido). Mes sale acotado por el Año elegido
// (si hay uno) — si no hay Año elegido, se listan los meses distintos de
// TODAS las transacciones, sin importar el año.
public class OpcionMesReporteResponse
{
    public int Valor { get; set; }
}

public class OpcionAnioReporteResponse
{
    public int Valor { get; set; }
}

public class OpcionesFiltroReporteResponse
{
    public IReadOnlyList<OpcionEstadoReporteResponse> Estados { get; set; } = new List<OpcionEstadoReporteResponse>();
    public IReadOnlyList<OpcionUsuarioReporteResponse> Usuarios { get; set; } = new List<OpcionUsuarioReporteResponse>();
    public IReadOnlyList<OpcionMarcaReporteResponse> Marcas { get; set; } = new List<OpcionMarcaReporteResponse>();
    public IReadOnlyList<OpcionMesReporteResponse> Meses { get; set; } = new List<OpcionMesReporteResponse>();
    public IReadOnlyList<OpcionAnioReporteResponse> Anios { get; set; } = new List<OpcionAnioReporteResponse>();
}

// ===== NUEVO (20 dic 2026): Sankey de 1 nivel para la pestaña Dashboard =====
// Un solo nodo origen "Total de transacciones" -> 11 ramas (una por cada
// EstadoTransaccion), cada una con su conteo, su monto (MontoSolicitado) y
// su porcentaje sobre el monto total del periodo filtrado. A diferencia de
// ObtenerResumenCentrosCostoAsync/ObtenerResumenUsuariosAsync, este SÍ
// incluye Rechazada/Cancelada (es un dashboard operativo de todo el
// periodo), igual que el DashboardEstatusResponse ya existente.
public class SankeyEstatusItem
{
    public int Estado { get; set; }
    public int Cantidad { get; set; }
    public decimal MontoSolicitado { get; set; }
    // Redondeado a 2 decimales en el service; 0 si MontoTotal es 0.
    public decimal Porcentaje { get; set; }
}

public class SankeyEstatusResponse
{
    public IReadOnlyList<SankeyEstatusItem> Ramas { get; set; } = new List<SankeyEstatusItem>();
    public decimal MontoTotal { get; set; }
    public int TotalTransacciones { get; set; }
}

// ===== Export 3: listado detallado de transacciones del periodo =====
// Columnas acordadas 19 dic 2026 (fusión de las 2 opciones planteadas):
// Folio, Usuario, Marca, Tipo, Estado, Monto solicitado, Fecha de
// creación, + fechas de aprobación (Coordinador/Ejecutivo), depósito y
// comprobación. A diferencia de los otros 2 reportes, SÍ incluye
// Rechazada/Cancelada (es un detalle de auditoría del periodo completo),
// igual que el dashboard de estatus.
public class DetalleTransaccionReporteItem
{
    public int Folio { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string Marca { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public decimal MontoSolicitado { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public DateTimeOffset? FechaAprobacionCoordinador { get; set; }
    public DateTimeOffset? FechaAprobacionEjecutivo { get; set; }
    public DateTimeOffset? FechaDeposito { get; set; }
    public DateTimeOffset? FechaComprobacion { get; set; }
}
