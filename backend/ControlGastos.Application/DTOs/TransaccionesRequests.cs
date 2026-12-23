// ============================================================
// ARCHIVO — reemplazar en:
// ControlGastos.Application/DTOs/TransaccionesRequests.cs
// ============================================================
// Cambios de esta entrega (21 nov 2026): ComentarioCancelacion /
// FechaCancelacion en TransaccionResponse, la clase CancelarTransaccionRequest
// ("Eliminar solicitud"), y ahora ListarTransaccionesFiltro — para el panel
// de Administrador/Finanzas (filtros de usuario, marca, estado, rango de
// FechaCreacion y rango de FechaDeposito).
//
// Cambio de esta entrega (3 dic 2026): nuevo ResumenMensualResponse — los 5
// indicadores de "Mi transacción" (Cuenta Individual, Gastado, Saldo,
// Excedente Comprobado, Remanente), todos acotados al MES EN CURSO con el
// mismo criterio que ya usa ObtenerCuotaDisponibleAsync para decidir si una
// solicitud excede presupuesto.
//
// Cambio de esta entrega (7 dic 2026, Caso 4 punto 5): nuevos
// SolicitarReactivacionRequest / ResponderReactivacionRequest (reemplazan
// el flujo directo de ReactivarTransaccionRequest), campos nuevos en
// TransaccionResponse (SolicitadoReactivacionPor/ComentarioSolicitud/
// FechaSolicitud) y en TransaccionDescuentoResponse (todo el detalle de la
// solicitud y su respuesta).
// ============================================================

using System.ComponentModel.DataAnnotations;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Application.DTOs;

// ===== Listado / Detalle =====

// Reemplaza los 3 parámetros sueltos que tenía ListarAsync antes
// (usuarioId, marcaId, estado) por un solo objeto, para poder agregar
// los filtros nuevos del panel de Administrador/Finanzas sin volver a
// cambiar la firma del método cada vez.
public class ListarTransaccionesFiltro
{
    public int? UsuarioId { get; set; }
    public int? MarcaId { get; set; }
    public int? Estado { get; set; }

    // Rango sobre Transaccion.FechaCreacion (cuándo se solicitó).
    public DateTimeOffset? FechaCreacionDesde { get; set; }
    public DateTimeOffset? FechaCreacionHasta { get; set; }

    // Rango sobre Transaccion.FechaDeposito (cuándo se depositó; deja
    // fuera las que aún no tienen depósito si se usa este filtro).
    public DateTimeOffset? FechaDepositoDesde { get; set; }
    public DateTimeOffset? FechaDepositoHasta { get; set; }

    // Corrección 6 dic 2026 (bug reportado en pruebas UI): el Aprobador
    // Ejecutivo solo debe ver/actuar sobre transacciones en Solicitada
    // cuando RequiereAprobacionEjecutivo = true (exceden la cuota del
    // usuario, o la marca tiene activado "Requiere segunda aprobación").
    // Cuando es false, el Coordinador la aprueba directo a Aprobada sin
    // que el Ejecutivo participe — antes el Ejecutivo veía TODAS las
    // Solicitada de su marca, le tocaran o no.
    //
    // Este campo lo decide SIEMPRE el servidor a partir del rol del token
    // (TransaccionesController.RolActual) — NUNCA se expone como query
    // param, para que no se pueda omitir y saltarse el filtro de alcance.
    public bool SoloRequiereEjecutivoEnSolicitada { get; set; }
}

// ===== Opciones de filtro en cascada (panel Administrador/Finanzas) =====
// Agregado 18 dic 2026: GET /transacciones/opciones-filtro. Para cada uno
// de los 3 dropdowns (Estado, Usuario, Marca) regresa SOLO los valores que
// existen de verdad entre las transacciones que ya pasan los DEMÁS filtros
// activos (ignorando el propio) — mismo comportamiento "cascada" de un
// filtro de Excel/Power BI: si ya filtraste por Usuario, el dropdown de
// Estado solo muestra los estados que tiene ESE usuario; si filtras por
// Marca, el dropdown de Usuario solo muestra los usuarios de esa marca.
public class OpcionesFiltroTransaccionesResponse
{
    public IReadOnlyList<OpcionEstadoResponse> Estados { get; set; } = new List<OpcionEstadoResponse>();
    public IReadOnlyList<OpcionUsuarioResponse> Usuarios { get; set; } = new List<OpcionUsuarioResponse>();
    public IReadOnlyList<OpcionMarcaResponse> Marcas { get; set; } = new List<OpcionMarcaResponse>();
}

public class OpcionEstadoResponse
{
    public int Valor { get; set; }
}

public class OpcionUsuarioResponse
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
}

public class OpcionMarcaResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

public class TransaccionResponse
{
    public int Id { get; set; }
    public TipoTransaccion TipoTransaccion { get; set; }
    public EstadoTransaccion Estado { get; set; }

    public int UsuarioId { get; set; }
    public string Usuario { get; set; } = string.Empty;

    // Agregado 18 dic 2026: para el filtro de Marca del panel de
    // Administrador/Finanzas (antes no venía y el frontend no tenía forma
    // de saber la marca de cada transacción salvo vía Centro de Costo).
    // Se resuelve igual que en el resto del service: Usuario.Proyecto.Marca.
    public int MarcaId { get; set; }
    public string Marca { get; set; } = string.Empty;

    public int CentroCostoId { get; set; }
    public string CentroCosto { get; set; } = string.Empty;

    public decimal MontoSolicitado { get; set; }
    public decimal? MontoAprobado { get; set; }
    public decimal? MontoDepositado { get; set; }
    public decimal MontoComprobado { get; set; }

    public TipoDiferenciaComprobacion? TipoDiferenciaComprobacion { get; set; }
    public decimal? MontoDiferencia { get; set; }
    public decimal? MontoExcedente { get; set; }

    public bool ExcedePresupuesto { get; set; }
    public bool RequiereAprobacionEjecutivo { get; set; }

    public string? Justificacion { get; set; }
    public string? JustificacionEditar { get; set; }

    public int? TransaccionOrigenId { get; set; }

    public string? AprobadoPorCoordinador { get; set; }
    public DateTimeOffset? FechaAprobacionCoordinador { get; set; }

    public string? AprobadoPorEjecutivo { get; set; }
    public DateTimeOffset? FechaAprobacionEjecutivo { get; set; }

    // Nombre del Aprobador Ejecutivo asignado a la marca de esta
    // transacción (vía AprobadorMarcas), solo cuando RequiereAprobacionEjecutivo
    // = true y AÚN no ha aprobado (AprobadoPorEjecutivo es null) — para
    // mostrar en el aviso "Esta solicitud requiere también la aprobación
    // de {nombre}" ANTES de que el Coordinador apruebe (Task #182, 5 dic 2026).
    public string? NombreAprobadorEjecutivo { get; set; }

    public string? RechazadoPor { get; set; }
    public DateTimeOffset? FechaRechazo { get; set; }
    public string? MotivoRechazo { get; set; }
    public bool? PermiteEditarYReenviar { get; set; }

    // Clave SAT que falta en el catálogo, cuando Estado == PendienteCatalogoSat.
    // Se usa para mostrar la advertencia en pantalla.
    public string? ClaveProductoServicioPendiente { get; set; }

    public DateTimeOffset? FechaDeposito { get; set; }
    public DateTimeOffset? FechaComprobacion { get; set; }
    public DateTimeOffset? FechaCierre { get; set; }

    // Llenos solo cuando Estado == Cancelada (el propio Usuario eliminó su
    // solicitud mientras estaba en Solicitada).
    public string? ComentarioCancelacion { get; set; }
    public DateTimeOffset? FechaCancelacion { get; set; }

    public DateTimeOffset FechaCreacion { get; set; }

    public IReadOnlyList<TransaccionComprobanteResponse> Comprobantes { get; set; } = new List<TransaccionComprobanteResponse>();

    // Aviso informativo que acompaña una respuesta EXITOSA (no es un error:
    // el controller sigue devolviendo 200 OK). Ej.: cuando el Coordinador
    // aprueba una transacción que requiere también al Ejecutivo.
    public string? MensajeInformativo { get; set; }

    // ===== Caso 4, punto 5 (7 dic 2026): solo llenos cuando
    // Estado == Reactivar (solicitud de reactivación en espera de
    // Administrador/Finanzas). =====
    public string? SolicitadoReactivacionPor { get; set; }
    public string? ComentarioSolicitudReactivacion { get; set; }
    public DateTimeOffset? FechaSolicitudReactivacion { get; set; }

    // Corrección Caso 4 punto 5 (8 dic 2026): true si el TransaccionDescuento
    // vigente YA tiene una solicitud de reactivación (sin importar si ya fue
    // aceptada o rechazada) — regla acordada: solo se permite 1 solicitud
    // por transacción, para siempre. El frontend usa este campo (y NO el
    // Estado) para decidir si debe mostrar el icono de "Solicitar
    // reactivación" al Aprobador Ejecutivo, evitando el ciclo de volver a
    // solicitar tras un rechazo.
    public bool YaSolicitoReactivacion { get; set; }
}

public class TransaccionComprobanteResponse
{
    public int Id { get; set; }
    public TipoComprobante TipoComprobante { get; set; }
    public string? RutaArchivoXml { get; set; }
    public string? RutaArchivoPdf { get; set; }
    // Evidencia (foto del depósito) de la devolución de Remanente.
    public string? RutaArchivoFichas { get; set; }
    public Guid? Uuid { get; set; }
    public string? RfcEmisor { get; set; }
    public string? NombreEmisor { get; set; }
    public string? RfcReceptor { get; set; }
    public string? NombreReceptor { get; set; }
    public string? ClaveProductoServicio { get; set; }
    public decimal? Subtotal { get; set; }
    public decimal? Total { get; set; }
    public decimal? TotalImpuestosTrasladados { get; set; }
    public decimal? ImporteIva { get; set; }
    public decimal? TasaIva { get; set; }
    public int? TipoGastoId { get; set; }
    public string? TipoGasto { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
}

// Resumen de indicadores del MES EN CURSO para el propio Usuario (pantalla
// "Mi transacción"). Todos los montos se calculan con el mismo criterio de
// periodo que ObtenerCuotaDisponibleAsync (FechaDeposito si ya existe,
// si no FechaCreacion, dentro del mes calendario actual), excluyendo
// siempre Rechazada y Cancelada (nunca comprometieron dinero real).
public class ResumenMensualResponse
{
    // CuotaIndividual del usuario (tope mensual fijo, no depende del mes).
    public decimal CuentaIndividual { get; set; }

    // Suma de MontoSolicitado de transacciones del mes en curso (mismo
    // cálculo que "comprometido" en ObtenerCuotaDisponibleAsync).
    public decimal Gastado { get; set; }

    // CuentaIndividual - Gastado (puede ser negativo si ya excede).
    public decimal Saldo { get; set; }

    // Suma de MontoExcedente de transacciones del mes en curso.
    public decimal ExcedenteComprobado { get; set; }

    // Suma de MontoDiferencia (tipo Remanente) de transacciones del mes en curso.
    public decimal Remanente { get; set; }

    // Nuevo indicador (6 dic 2026): suma de MontoDiferencia de
    // transacciones del mes en curso que ACTUALMENTE están en Estado =
    // Descuento (9) — el monto que se le va a descontar de nómina al
    // usuario. A diferencia de Remanente (arriba), este no incluye
    // transacciones con remanente pendiente que todavía siguen en
    // SaldoPendiente (no han llegado a Descuento).
    public decimal Descuento { get; set; }
}

public class TransaccionHistorialResponse
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public TipoEventoTransaccion TipoEvento { get; set; }
    public string? Detalle { get; set; }
    public DateTimeOffset FechaEvento { get; set; }
}

// ===== Crear (Solicitud de dinero / Reembolso) =====

public class CrearTransaccionRequest
{
    [Required]
    public TipoTransaccion TipoTransaccion { get; set; }

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto solicitado debe ser mayor a 0.")]
    public decimal MontoSolicitado { get; set; }

    [MaxLength(500)]
    public string? Justificacion { get; set; }
}

// ===== Aprobar / Rechazar =====

public class AprobarTransaccionRequest
{
    // Monto aprobado puede diferir del solicitado (ej. ajustado por el Aprobador).
    // Si se omite, se usa el MontoSolicitado tal cual.
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto aprobado debe ser mayor a 0.")]
    public decimal? MontoAprobado { get; set; }
}

public class RechazarTransaccionRequest
{
    [Required]
    [MaxLength(500)]
    public string MotivoRechazo { get; set; } = string.Empty;

    [Required]
    public bool PermiteEditarYReenviar { get; set; }
}

public class EditarYReenviarTransaccionRequest
{
    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto solicitado debe ser mayor a 0.")]
    public decimal MontoSolicitado { get; set; }

    [MaxLength(500)]
    public string? Justificacion { get; set; }
}

// "Eliminar solicitud": el comentario es obligatorio, explica el motivo
// por el que el Usuario elimina su propia solicitud (soft delete, solo
// mientras Estado == Solicitada).
public class CancelarTransaccionRequest
{
    [Required]
    [MaxLength(500)]
    public string ComentarioCancelacion { get; set; } = string.Empty;
}

// ===== Depositar =====

public class DepositarTransaccionRequest
{
    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto depositado debe ser mayor a 0.")]
    public decimal MontoDepositado { get; set; }
}

// ===== Comprobar =====

// Consulta previa: dada una clave SAT leída del XML, ¿qué Tipos de Gasto
// existen para ella en el catálogo? El frontend la llama antes de mostrar
// (o no) el selector de Tipo de Gasto al usuario.
public class OpcionesTipoGastoResponse
{
    public string ClaveProductoServicio { get; set; } = string.Empty;
    public bool ExisteEnCatalogo { get; set; }
    public IReadOnlyList<OpcionTipoGastoResponse> Opciones { get; set; } = new List<OpcionTipoGastoResponse>();
}

public class OpcionTipoGastoResponse
{
    public int CatalogoProductosSatId { get; set; }
    public int TipoDeGastoId { get; set; }
    public string TipoDeGasto { get; set; } = string.Empty;
}

public class AgregarComprobanteRequest
{
    [Required]
    public TipoComprobante TipoComprobante { get; set; } = TipoComprobante.Comprobacion;

    public string? RutaArchivoXml { get; set; }
    public string? RutaArchivoPdf { get; set; }

    // Evidencia (foto del depósito) de la devolución de Remanente — solo
    // para TipoComprobante = Remanente; en Comprobacion queda en null.
    public string? RutaArchivoFichas { get; set; }

    // Datos ya extraídos del XML en el frontend/otro endpoint de lectura,
    // que se envían aquí para guardarse junto con el comprobante.
    public Guid? Uuid { get; set; }
    public string? RfcEmisor { get; set; }
    public string? NombreEmisor { get; set; }
    public string? RfcReceptor { get; set; }
    public string? NombreReceptor { get; set; }

    // No es [Required]: un comprobante TipoComprobante = Remanente no se
    // homologa contra el catálogo SAT y no necesita ClaveProductoServicio
    // (ver regla en AgregarComprobanteAsync).
    public string? ClaveProductoServicio { get; set; }

    public decimal? Subtotal { get; set; }
    public decimal? Total { get; set; }
    public decimal? TotalImpuestosTrasladados { get; set; }
    public decimal? ImporteIva { get; set; }
    public decimal? TasaIva { get; set; }

    // Obligatorio solo cuando OpcionesTipoGastoResponse.Opciones.Count > 1
    // para esa ClaveProductoServicio; si solo hay una opción, se ignora
    // este valor y se asigna automáticamente la única existente.
    public int? TipoGastoIdElegido { get; set; }
}

public class CerrarTransaccionRequest
{
    // Reservado por si en el futuro se necesita algo más al cerrar;
    // por ahora el cierre es automático al terminar de comprobar sin
    // remanente pendiente.
}

// ===== Job de descuentos (remanente vencido) =====

// Resultado de correr el job (automático o manual): qué transacciones se
// marcaron como Descuento en esta ejecución.
public class AplicarDescuentosResponse
{
    public int TransaccionesMarcadas { get; set; }
    public IReadOnlyList<int> TransaccionesIds { get; set; } = new List<int>();
    public DateTimeOffset FechaEjecucion { get; set; }
}

// Administrador o Finanzas (rol Finanzas agregado 20 nov 2026). El
// comentario es obligatorio: explica por qué se reactiva la transacción
// antes de que el descuento se aplique en nómina.
//
// NOTA (7 dic 2026): este endpoint/request directo queda en desuso a
// partir del Caso 4 punto 5 — ver SolicitarReactivacionRequest /
// ResponderReactivacionRequest más abajo. Se conserva sin borrar por si
// hiciera falta revertir el flujo nuevo.
public class ReactivarTransaccionRequest
{
    [Required]
    [MaxLength(500)]
    public string ComentarioReactivacion { get; set; } = string.Empty;
}

// ===== Solicitud de reactivación (Caso 4, punto 5 — 7 dic 2026) =====

// El Aprobador Ejecutivo de la marca solicita que Administrador/Finanzas
// reactiven una transacción en Estado = Descuento. El motivo es
// obligatorio (es el único "criterio objetivo" que se le exige: debe
// justificar por escrito por qué pide la excepción).
public class SolicitarReactivacionRequest
{
    [Required]
    [MaxLength(500)]
    public string ComentarioSolicitud { get; set; } = string.Empty;
}

// Administrador o Finanzas responden una transacción en Estado =
// Reactivar. Aceptar = true -> pasa a SaldoPendiente. Aceptar = false ->
// regresa a Descuento. El comentario es obligatorio en ambos casos (motivo
// de aceptación o de rechazo).
public class ResponderReactivacionRequest
{
    [Required]
    public bool Aceptar { get; set; }

    [Required]
    [MaxLength(500)]
    public string Comentario { get; set; } = string.Empty;
}

// Historial de descuentos de nómina de una transacción (para el panel de
// Administrador/Finanzas: ver si ya se aplicó, o si se reactivó y por quién).
public class TransaccionDescuentoResponse
{
    public int Id { get; set; }
    public decimal MontoDescuento { get; set; }
    public bool DescuentoAplicado { get; set; }
    public bool Reactivado { get; set; }
    public string? ReactivadoPorUsuario { get; set; }
    public string? ComentarioReactivacion { get; set; }
    public DateTimeOffset FechaGeneracion { get; set; }

    // ===== Caso 4, punto 5 (7 dic 2026): flujo de solicitud. =====
    public bool ReactivacionSolicitada { get; set; }
    public string? SolicitadoPorUsuario { get; set; }
    public string? ComentarioSolicitudReactivacion { get; set; }
    public DateTimeOffset? FechaSolicitudReactivacion { get; set; }

    // Null mientras sigue en espera (Estado = Reactivar).
    public bool? SolicitudAceptada { get; set; }
    public string? RespondidoPorUsuario { get; set; }
    public string? ComentarioRechazoReactivacion { get; set; }
    public DateTimeOffset? FechaRespuestaReactivacion { get; set; }
}
