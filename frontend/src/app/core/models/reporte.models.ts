// ============================================================
// NUEVO ARCHIVO: src/app/core/models/reporte.models.ts
// ============================================================
// Modelos del Módulo 5 (Reportes y dashboard). Reflejan exactamente los
// DTOs de ControlGastos.Application/DTOs/ReportesRequests.cs (backend).

export interface FiltroReporte {
  marcaId?: number;
  mes?: number;
  anio?: number;
  fechaDesde?: string;
  fechaHasta?: string;
  // Nuevos (20 dic 2026): solo se usan desde la pestaña Centros de Costo.
  estado?: number;
  usuarioId?: number;
}

export interface ResumenCentroCosto {
  centroCostoId: number;
  centroCosto: string;
  marcaId: number;
  marca: string;
  presupuestoTotal: number;
  gastado: number;
  saldo: number;
  porcentajeUsado: number;
}

export interface ResumenUsuario {
  usuarioId: number;
  usuario: string;
  marcaId: number;
  marca: string;
  cuotaIndividual: number;
  gastado: number;
  saldo: number;
}

export interface DashboardEstatusItem {
  estado: number;
  cantidad: number;
  montoSolicitado: number;
}

export interface DashboardEstatus {
  porEstado: DashboardEstatusItem[];
  totalTransacciones: number;
}

// ===== Nuevos (20 dic 2026) =====

// Opciones en cascada de los 3 dropdowns de la pestaña Centros de Costo.
// Reflejan OpcionesFiltroReporteResponse del backend.
export interface OpcionEstadoReporte {
  valor: number;
}

export interface OpcionUsuarioReporte {
  id: number;
  nombreCompleto: string;
}

export interface OpcionMarcaReporte {
  id: number;
  nombre: string;
}

// Mes/Año (20 dic 2026): el usuario pidió que estos dropdowns también
// muestren solo lo que realmente existe en la base de datos.
export interface OpcionMesReporte {
  valor: number;
}

export interface OpcionAnioReporte {
  valor: number;
}

export interface OpcionesFiltroReporte {
  estados: OpcionEstadoReporte[];
  usuarios: OpcionUsuarioReporte[];
  marcas: OpcionMarcaReporte[];
  meses: OpcionMesReporte[];
  anios: OpcionAnioReporte[];
}

// Datos del Sankey de 1 nivel (Total -> 11 ramas de Estatus) de la
// pestaña Dashboard. Reflejan SankeyEstatusResponse del backend.
export interface SankeyEstatusItem {
  estado: number;
  cantidad: number;
  montoSolicitado: number;
  porcentaje: number;
}

export interface SankeyEstatus {
  ramas: SankeyEstatusItem[];
  montoTotal: number;
  totalTransacciones: number;
}

// Mismo diccionario numero->nombre que NUMERO_A_ESTADO_TRANSACCION en
// transaccion.models.ts, usado para traducir el campo "estado" (numérico)
// que entrega el dashboard operativo a la etiqueta/color ya conocidos.
//
// CORREGIDO 21 dic 2026: esta copia estaba desfasada por 1 (empezaba en 0
// en vez de 1), mientras que el enum real del backend
// (ControlGastos.Domain.Entities.EstadoTransaccion) y el propio
// NUMERO_A_ESTADO_TRANSACCION en transaccion.models.ts empiezan en 1. El
// desfase hacía que, por ejemplo, Estado=5 (Cerrada en la BD) se mostrara
// como "Rechazada" en el dashboard, y nunca aparecieran Cerrada/Eliminada
// con su nombre correcto. Verificado contra Transaccion.cs línea por línea.
export const NUMERO_A_ESTADO_REPORTE: Record<number, string> = {
  1: 'Solicitada',
  2: 'Aprobada',
  3: 'Depositada',
  4: 'Comprobada',
  5: 'Cerrada',
  6: 'Rechazada',
  7: 'PendienteCatalogoSat',
  8: 'SaldoPendiente',
  9: 'Descuento',
  10: 'Cancelada',
  11: 'Reactivar'
};
