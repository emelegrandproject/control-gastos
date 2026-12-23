// ============================================================
// REEMPLAZA: src/app/core/models/transaccion.models.ts
// ============================================================
// Cambio de esta entrega (3 dic 2026): nueva interfaz ResumenMensual
// (indicadores de "Mi transacción").
//
// Cambio de esta entrega (4 dic 2026): nuevo campo rutaArchivoFichas en
// TransaccionComprobante y AgregarComprobantePayload — evidencia de la
// devolución de Remanente, separada de rutaArchivoPdf.
//
// Cambio de esta entrega (5 dic 2026, Task #182): nuevo campo
// nombreAprobadorEjecutivo en Transaccion — nombre del Aprobador
// Ejecutivo de la marca, para el aviso "Esta solicitud requiere también
// la aprobación de {nombre}" en el diálogo de aprobación.
//
// Cambio de esta entrega (7 dic 2026, Caso 4 punto 5): nuevo estado
// 'Reactivar' (11), nuevos payloads SolicitarReactivacionPayload /
// ResponderReactivacionPayload (reemplazan el flujo directo de
// ReactivarTransaccionPayload), y campos nuevos en Transaccion/
// TransaccionDescuento para todo el detalle de la solicitud y su
// respuesta.
// ============================================================

export type TipoTransaccion = 'SolicitudDinero' | 'Reembolso';

export type EstadoTransaccion =
  | 'Solicitada'
  | 'Aprobada'
  | 'Depositada'
  | 'Comprobada'
  | 'Cerrada'
  | 'Rechazada'
  | 'PendienteCatalogoSat'
  | 'SaldoPendiente'
  | 'Descuento'
  | 'Cancelada'
  // Caso 4, punto 5 (7 dic 2026): el Aprobador Ejecutivo solicitó
  // reactivación de una transacción en Descuento; en espera de que
  // Administrador/Finanzas la acepten (-> SaldoPendiente) o rechacen
  // (-> Descuento).
  | 'Reactivar';

export type TipoDiferenciaComprobacion = 'SinDiferencia' | 'Excedente' | 'Remanente';

export type TipoComprobante = 'Comprobacion' | 'Remanente';

export type TipoEventoTransaccion =
  | 'Creada'
  | 'Aprobada'
  | 'Rechazada'
  | 'EditadaYReenviada'
  | 'Depositada'
  | 'Comprobada'
  | 'RemanenteComprobado'
  | 'Cerrada'
  | 'MarcadaParaDescuento'
  | 'ReactivadaPorAdministrador'
  | 'Cancelada'
  // Caso 4, punto 5 (7 dic 2026).
  | 'SolicitudReactivacion'
  | 'ReactivacionAceptada'
  | 'ReactivacionRechazada';

export interface TransaccionComprobante {
  id: number;
  tipoComprobante: TipoComprobante;
  rutaArchivoXml: string | null;
  rutaArchivoPdf: string | null;
  // Evidencia (foto del depósito) de la devolución de Remanente.
  rutaArchivoFichas: string | null;
  uuid: string | null;
  rfcEmisor: string | null;
  nombreEmisor: string | null;
  rfcReceptor: string | null;
  nombreReceptor: string | null;
  claveProductoServicio: string | null;
  subtotal: number | null;
  total: number | null;
  totalImpuestosTrasladados: number | null;
  importeIva: number | null;
  tasaIva: number | null;
  tipoGastoId: number | null;
  tipoGasto: string | null;
  fechaCreacion: string;
}

export interface Transaccion {
  id: number;
  tipoTransaccion: TipoTransaccion;
  estado: EstadoTransaccion;

  usuarioId: number;
  usuario: string;

  // Agregado 18 dic 2026: filtro de Marca del panel de Administrador/
  // Finanzas (antes no venía; el modelo solo traía Centro de Costo).
  marcaId: number;
  marca: string;

  centroCostoId: number;
  centroCosto: string;

  montoSolicitado: number;
  montoAprobado: number | null;
  montoDepositado: number | null;
  montoComprobado: number;

  tipoDiferenciaComprobacion: TipoDiferenciaComprobacion | null;
  montoDiferencia: number | null;
  montoExcedente: number | null;

  excedePresupuesto: boolean;
  requiereAprobacionEjecutivo: boolean;

  justificacion: string | null;
  justificacionEditar: string | null;

  transaccionOrigenId: number | null;

  aprobadoPorCoordinador: string | null;
  fechaAprobacionCoordinador: string | null;

  aprobadoPorEjecutivo: string | null;
  fechaAprobacionEjecutivo: string | null;

  // Nombre del Aprobador Ejecutivo de la marca, solo cuando
  // requiereAprobacionEjecutivo = true y aún no ha aprobado — para el
  // aviso "Esta solicitud requiere también la aprobación de {nombre}"
  // (Task #182, 5 dic 2026).
  nombreAprobadorEjecutivo: string | null;

  rechazadoPor: string | null;
  fechaRechazo: string | null;
  motivoRechazo: string | null;
  permiteEditarYReenviar: boolean | null;

  claveProductoServicioPendiente: string | null;

  fechaDeposito: string | null;
  fechaComprobacion: string | null;
  fechaCierre: string | null;

  // Llenos solo cuando estado === 'Cancelada' (el propio Usuario eliminó
  // su solicitud mientras estaba en Solicitada).
  comentarioCancelacion: string | null;
  fechaCancelacion: string | null;

  fechaCreacion: string;

  comprobantes: TransaccionComprobante[];

  mensajeInformativo: string | null;

  // Llenos solo cuando estado === 'Reactivar' (solicitud de reactivación
  // en espera de Administrador/Finanzas) — Caso 4 punto 5, 7 dic 2026.
  solicitadoReactivacionPor: string | null;
  comentarioSolicitudReactivacion: string | null;
  fechaSolicitudReactivacion: string | null;

  // Corrección Caso 4 punto 5 (8 dic 2026): true si esta transacción YA
  // tuvo una solicitud de reactivación (aceptada o rechazada), sin importar
  // el estado actual — regla: solo se permite 1 solicitud por transacción,
  // para siempre. Úsalo (y no el estado) para decidir si mostrar el icono
  // de "Solicitar reactivación" al Aprobador Ejecutivo.
  yaSolicitoReactivacion: boolean;
}

// ===== Resumen mensual ("Mi transacción": 5 indicadores del mes en curso) =====
// Espeja ResumenMensualResponse del backend (GET /transacciones/mi-resumen).

export interface ResumenMensual {
  cuentaIndividual: number;
  gastado: number;
  saldo: number;
  excedenteComprobado: number;
  remanente: number;

  // Nuevo indicador (6 dic 2026): monto a descontar de nómina del mes en
  // curso, de transacciones que actualmente están en Estado = Descuento.
  descuento: number;
}

export interface TransaccionHistorial {
  id: number;
  usuarioId: number;
  usuario: string;
  tipoEvento: TipoEventoTransaccion;
  detalle: string | null;
  fechaEvento: string;
}

// ===== Crear (Solicitud de dinero / Reembolso) =====

export interface CrearTransaccionPayload {
  tipoTransaccion: TipoTransaccion;
  montoSolicitado: number;
  justificacion: string | null;
}

// ===== Aprobar / Rechazar =====

export interface AprobarTransaccionPayload {
  montoAprobado: number | null;
}

export interface RechazarTransaccionPayload {
  motivoRechazo: string;
  permiteEditarYReenviar: boolean;
}

export interface EditarYReenviarTransaccionPayload {
  montoSolicitado: number;
  justificacion: string | null;
}

// ===== Eliminar solicitud (soft delete, solo el dueño, solo Solicitada) =====

export interface CancelarTransaccionPayload {
  comentarioCancelacion: string;
}

// ===== Depositar (Administrador / Finanzas) =====

export interface DepositarTransaccionPayload {
  montoDepositado: number;
}

// ===== Comprobar =====

export interface OpcionTipoGasto {
  catalogoProductosSatId: number;
  tipoDeGastoId: number;
  tipoDeGasto: string;
}

export interface OpcionesTipoGastoResponse {
  claveProductoServicio: string;
  existeEnCatalogo: boolean;
  opciones: OpcionTipoGasto[];
}

export interface AgregarComprobantePayload {
  tipoComprobante: TipoComprobante;

  rutaArchivoXml: string | null;
  rutaArchivoPdf: string | null;
  // Evidencia (foto del depósito) de la devolución de Remanente — solo
  // para tipoComprobante = 'Remanente'; en 'Comprobacion' queda en null.
  rutaArchivoFichas: string | null;

  uuid: string | null;
  rfcEmisor: string | null;
  nombreEmisor: string | null;
  rfcReceptor: string | null;
  nombreReceptor: string | null;

  // null para TipoComprobante = Remanente (no se homologa contra SAT).
  claveProductoServicio: string | null;

  subtotal: number | null;
  total: number | null;
  totalImpuestosTrasladados: number | null;
  importeIva: number | null;
  tasaIva: number | null;

  tipoGastoIdElegido: number | null;
}

// ===== Job de descuentos (remanente vencido) =====

export interface AplicarDescuentosResponse {
  transaccionesMarcadas: number;
  transaccionesIds: number[];
  fechaEjecucion: string;
}

// NOTA (7 dic 2026): el flujo directo queda en desuso — ver
// SolicitarReactivacionPayload / ResponderReactivacionPayload más abajo.
export interface ReactivarTransaccionPayload {
  comentarioReactivacion: string;
}

// ===== Solicitud de reactivación (Caso 4, punto 5 — 7 dic 2026) =====

export interface SolicitarReactivacionPayload {
  comentarioSolicitud: string;
}

export interface ResponderReactivacionPayload {
  aceptar: boolean;
  comentario: string;
}

export interface TransaccionDescuento {
  id: number;
  montoDescuento: number;
  descuentoAplicado: boolean;
  reactivado: boolean;
  reactivadoPorUsuario: string | null;
  comentarioReactivacion: string | null;
  fechaGeneracion: string;

  // ===== Caso 4, punto 5 (7 dic 2026): flujo de solicitud. =====
  reactivacionSolicitada: boolean;
  solicitadoPorUsuario: string | null;
  comentarioSolicitudReactivacion: string | null;
  fechaSolicitudReactivacion: string | null;

  // Null mientras sigue en espera (Estado = Reactivar).
  solicitudAceptada: boolean | null;
  respondidoPorUsuario: string | null;
  comentarioRechazoReactivacion: string | null;
  fechaRespuestaReactivacion: string | null;
}

// ===== Subida de archivos (comprobantes) =====

export interface SubirComprobanteResponse {
  url: string;
}

// ===== Datos extraídos del XML CFDI en el navegador =====
// (parseo en el propio Angular; ver transaccion-comprobante-dialog)

export interface DatosCfdiExtraidos {
  uuid: string;
  rfcEmisor: string;
  nombreEmisor: string | null;
  rfcReceptor: string;
  nombreReceptor: string | null;
  claveProductoServicio: string;
  subtotal: number;
  total: number;
  totalImpuestosTrasladados: number | null;
  importeIva: number | null;
  tasaIva: number | null;
}

// ===== Panel Administrador / Finanzas (listado con filtros) =====
// Espeja ListarTransaccionesFiltro del backend (query params de
// GET /transacciones). Todos los campos son opcionales: el que no se
// mande, no se envía como query param.

export interface ListarTransaccionesFiltro {
  usuarioId?: number;
  marcaId?: number;
  estado?: number;
  fechaCreacionDesde?: string;
  fechaCreacionHasta?: string;
  fechaDepositoDesde?: string;
  fechaDepositoHasta?: string;
}

// ===== Opciones de filtro en cascada (panel Administrador/Finanzas) =====
// Espeja OpcionesFiltroTransaccionesResponse del backend (GET
// /transacciones/opciones-filtro). Agregado 18 dic 2026: cada dropdown
// (Estatus/Usuario/Marca) se repuebla con SOLO los valores que existen de
// verdad entre las transacciones que ya cumplen los demás filtros activos
// (comportamiento tipo Excel/Power BI).
export interface OpcionEstadoFiltro {
  valor: number;
}

export interface OpcionUsuarioFiltro {
  id: number;
  nombreCompleto: string;
}

export interface OpcionMarcaFiltro {
  id: number;
  nombre: string;
}

export interface OpcionesFiltroTransacciones {
  estados: OpcionEstadoFiltro[];
  usuarios: OpcionUsuarioFiltro[];
  marcas: OpcionMarcaFiltro[];
}

// Mapeo EstadoTransaccion (string) -> valor numérico que guarda el enum en
// el backend (ControlGastos.Domain.Entities.EstadoTransaccion). Necesario
// porque GET /transacciones?estado=N espera el número, no el nombre.
export const ESTADO_TRANSACCION_A_NUMERO: Record<EstadoTransaccion, number> = {
  Solicitada: 1,
  Aprobada: 2,
  Depositada: 3,
  Comprobada: 4,
  Cerrada: 5,
  Rechazada: 6,
  PendienteCatalogoSat: 7,
  SaldoPendiente: 8,
  Descuento: 9,
  Cancelada: 10,
  Reactivar: 11
};

// Mapeo inverso (18 dic 2026): necesario para traducir los valores
// numéricos que regresa GET /transacciones/opciones-filtro de vuelta a
// EstadoTransaccion, y así poder reusar las etiquetas ya definidas en
// transacciones-admin.ts (opcionesEstado) en vez de duplicarlas.
export const NUMERO_A_ESTADO_TRANSACCION: Record<number, EstadoTransaccion> = {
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
