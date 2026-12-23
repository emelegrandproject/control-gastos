// ============================================================
// ARCHIVO — reemplazar en:
// ControlGastos.Domain/Entities/Transaccion.cs
// ============================================================
// Cambios de esta entrega (21 nov 2026): EstadoTransaccion.Cancelada,
// TipoEventoTransaccion.Cancelada, y los campos ComentarioCancelacion /
// FechaCancelacion en Transaccion — para "Eliminar solicitud" (soft
// delete, solo si Estado == Solicitada, ver TransaccionService.CancelarAsync).
//
// Cambio de esta entrega (4 dic 2026): nueva propiedad RutaArchivoFichas en
// TransaccionComprobante, justo al lado de RutaArchivoPdf. La evidencia del
// depósito de devolución de Remanente (antes guardada en RutaArchivoPdf)
// ahora va en este campo propio — ver TransaccionService.cs
// (AgregarComprobanteRemanenteAsync) y transaccion-remanente-dialog.ts.
// Requiere migración de EF Core (columna nueva, nullable).
//
// Cambio de esta entrega (7 dic 2026, Caso 4 punto 5 — guía de pruebas UI):
// nuevo EstadoTransaccion.Reactivar y 3 nuevos TipoEventoTransaccion
// (SolicitudReactivacion/ReactivacionAceptada/ReactivacionRechazada). El
// botón directo de "Reactivar" de Administrador/Finanzas se reemplaza por
// un flujo de 2 pasos: el Aprobador Ejecutivo de la marca SOLICITA la
// reactivación (con motivo obligatorio) y Administrador/Finanzas la
// Aceptan o Rechazan (cada uno con su propio motivo). Todo se guarda en el
// MISMO TransaccionDescuento vigente (bitácora ya existente), con 8
// columnas nuevas — ver comentario sobre esa clase más abajo. Requiere
// migración de EF Core (columnas nuevas, todas nullable salvo
// ReactivacionSolicitada bool con default false).
// ============================================================

namespace ControlGastos.Domain.Entities;

public enum TipoTransaccion
{
    SolicitudDinero = 1,
    Reembolso = 2
}

public enum EstadoTransaccion
{
    Solicitada = 1,
    Aprobada = 2,
    Depositada = 3,
    Comprobada = 4,
    Cerrada = 5,
    Rechazada = 6,
    PendienteCatalogoSat = 7,
    // Remanente comprobado < depositado: queda pendiente de que el usuario
    // agregue el comprobante de devolución (TipoComprobante.Remanente)
    // antes de poder cerrarse.
    SaldoPendiente = 8,
    // El remanente de una transacción en SaldoPendiente no se comprobó
    // durante todo el mes del depósito (FechaDeposito): el job del día 4
    // del mes siguiente la encuentra todavía en SaldoPendiente y la pasa
    // a Descuento, generando un registro en TransaccionDescuentos para
    // aplicarlo en nómina. Bloqueada para comprobación hasta que el
    // Administrador la reactive (vuelve a SaldoPendiente).
    Descuento = 9,
    // Soft delete: el propio Usuario eliminó su solicitud mientras seguía
    // en Solicitada (antes de que un Aprobador la tocara). El registro NO
    // se borra físicamente — queda como rastro histórico, con el motivo en
    // ComentarioCancelacion — pero deja de aparecer como "transacción
    // activa" en el listado del Usuario (acordado 21 nov 2026).
    Cancelada = 10,
    // Caso 4, punto 5 (7 dic 2026): el Aprobador Ejecutivo de la marca
    // solicitó que Administrador/Finanzas reactiven esta transacción
    // (estaba en Descuento). Queda en espera de que la acepten (pasa a
    // SaldoPendiente) o la rechacen (regresa a Descuento). El ya NO
    // reactiva directo — ver TransaccionService.SolicitarReactivacionAsync
    // / ResponderReactivacionAsync.
    Reactivar = 11
}

public enum TipoDiferenciaComprobacion
{
    SinDiferencia = 0,
    Excedente = 1,
    Remanente = 2
}

public class Transaccion
{
    public int Id { get; set; }

    public TipoTransaccion TipoTransaccion { get; set; }
    public EstadoTransaccion Estado { get; set; } = EstadoTransaccion.Solicitada;

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public int CentroCostoId { get; set; }
    public CentroCosto CentroCosto { get; set; } = null!;

    public decimal MontoSolicitado { get; set; }
    public decimal? MontoAprobado { get; set; }
    public decimal? MontoDepositado { get; set; }
    public decimal MontoComprobado { get; set; }

    public TipoDiferenciaComprobacion? TipoDiferenciaComprobacion { get; set; }
    // Lleno SOLO cuando TipoDiferenciaComprobacion == Remanente (lo que
    // falta devolver al usuario); en los demás casos queda en 0.
    public decimal? MontoDiferencia { get; set; }
    // Lleno SOLO cuando TipoDiferenciaComprobacion == Excedente (lo que el
    // usuario comprobó de más); en los demás casos queda en 0.
    public decimal? MontoExcedente { get; set; }

    public bool ExcedePresupuesto { get; set; }
    public bool RequiereAprobacionEjecutivo { get; set; }

    public string? Justificacion { get; set; }

    // Se llena en EditarYReenviarAsync con la justificación corregida;
    // la Justificacion original (de la solicitud inicial) NUNCA se
    // sobreescribe, queda como rastro histórico.
    public string? JustificacionEditar { get; set; }

    public int? TransaccionOrigenId { get; set; }
    public Transaccion? TransaccionOrigen { get; set; }

    public int? AprobadoPorCoordinadorId { get; set; }
    public Usuario? AprobadoPorCoordinador { get; set; }
    public DateTimeOffset? FechaAprobacionCoordinador { get; set; }

    public int? AprobadoPorEjecutivoId { get; set; }
    public Usuario? AprobadoPorEjecutivo { get; set; }
    public DateTimeOffset? FechaAprobacionEjecutivo { get; set; }

    public int? RechazadoPorId { get; set; }
    public Usuario? RechazadoPor { get; set; }
    public DateTimeOffset? FechaRechazo { get; set; }
    public string? MotivoRechazo { get; set; }
    public bool? PermiteEditarYReenviar { get; set; }

    public DateTimeOffset? FechaDeposito { get; set; }
    public DateTimeOffset? FechaComprobacion { get; set; }
    public DateTimeOffset? FechaCierre { get; set; }

    // Llenos solo cuando el Usuario elimina su propia solicitud en estado
    // Solicitada (ver TransaccionService.CancelarAsync). ComentarioCancelacion
    // es obligatorio: el motivo que escribió el Usuario al eliminarla.
    public string? ComentarioCancelacion { get; set; }
    public DateTimeOffset? FechaCancelacion { get; set; }

    public DateTimeOffset FechaCreacion { get; set; }
    public DateTimeOffset? FechaActualizacion { get; set; }

    public ICollection<TransaccionComprobante> Comprobantes { get; set; } = new List<TransaccionComprobante>();
    public ICollection<TransaccionHistorial> Historial { get; set; } = new List<TransaccionHistorial>();
}

public enum TipoComprobante
{
    Comprobacion = 1,
    Remanente = 2
}

public class TransaccionComprobante
{
    public int Id { get; set; }

    public int TransaccionId { get; set; }
    public Transaccion Transaccion { get; set; } = null!;

    public TipoComprobante TipoComprobante { get; set; } = TipoComprobante.Comprobacion;

    public string? RutaArchivoXml { get; set; }
    public string? RutaArchivoPdf { get; set; }
    // Evidencia (imagen) del depósito de devolución de Remanente. Separado
    // de RutaArchivoPdf porque ese comprobante no es un CFDI/PDF de factura
    // (acordado 4 dic 2026).
    public string? RutaArchivoFichas { get; set; }

    // Datos extraídos del XML (CFDI 4.0)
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
    public TipoDeGasto? TipoGasto { get; set; }

    public int? CatalogoProductosSatId { get; set; }
    public CatalogoProductoSAT? CatalogoProductoSat { get; set; }

    public DateTimeOffset FechaCreacion { get; set; }
}

public enum TipoEventoTransaccion
{
    Creada = 1,
    Aprobada = 2,
    Rechazada = 3,
    EditadaYReenviada = 4,
    Depositada = 5,
    Comprobada = 6,
    RemanenteComprobado = 7,
    Cerrada = 8,
    // El job (automático o disparado a mano por el Administrador) marcó
    // esta transacción como Descuento por no comprobarse dentro del mes.
    MarcadaParaDescuento = 9,
    // El Administrador reactivó la transacción (Descuento -> SaldoPendiente).
    // Se conserva por compatibilidad con historial ya guardado; el flujo
    // directo ya no se usa a partir del 7 dic 2026 (ver SolicitudReactivacion).
    ReactivadaPorAdministrador = 10,
    // El Usuario eliminó (canceló) su propia solicitud mientras estaba en
    // Solicitada.
    Cancelada = 11,
    // Caso 4, punto 5 (7 dic 2026): el Aprobador Ejecutivo de la marca
    // solicitó la reactivación de una transacción en Descuento.
    SolicitudReactivacion = 12,
    // Administrador/Finanzas aceptó la solicitud (Reactivar -> SaldoPendiente).
    ReactivacionAceptada = 13,
    // Administrador/Finanzas rechazó la solicitud (Reactivar -> Descuento).
    ReactivacionRechazada = 14
}

public class TransaccionHistorial
{
    public int Id { get; set; }

    public int TransaccionId { get; set; }
    public Transaccion Transaccion { get; set; } = null!;

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public TipoEventoTransaccion TipoEvento { get; set; }
    public string? Detalle { get; set; }
    public DateTimeOffset FechaEvento { get; set; }
}

public class CorreoAdministrativo
{
    public int Id { get; set; }
    public string Correo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTimeOffset FechaCreacion { get; set; }
}

// Bitácora de descuentos de nómina generados cuando el remanente de una
// Transacción en SaldoPendiente no se comprobó dentro del plazo.
public class TransaccionDescuento
{
    public int Id { get; set; }

    public int TransaccionId { get; set; }
    public Transaccion Transaccion { get; set; } = null!;

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public decimal MontoDescuento { get; set; }

    // false = No (aún no se aplicó en nómina), true = Sí (ya se aplicó).
    public bool DescuentoAplicado { get; set; }

    // true = Administrador o Finanzas reactivó esta transacción (la
    // regresó de Descuento a SaldoPendiente) antes de que se aplicara en
    // nómina; el registro queda como rastro histórico, no se borra ni se
    // vuelve a usar. Si la transacción vuelve a vencer más adelante, se
    // genera un TransaccionDescuento NUEVO (este registro no se reutiliza).
    public bool Reactivado { get; set; }

    // Quién reactivó (Administrador o Finanzas, acordado 20 nov 2026).
    // Null mientras Reactivado = false.
    public int? ReactivadoPorUsuarioId { get; set; }
    public Usuario? ReactivadoPorUsuario { get; set; }

    // Motivo que escribe quien reactiva. Obligatorio cuando
    // Reactivado = true; queda en null mientras Reactivado = false.
    public string? ComentarioReactivacion { get; set; }

    // ===== Caso 4, punto 5 (7 dic 2026): flujo de SOLICITUD de
    // reactivación — reemplaza al botón directo de Administrador/Finanzas.
    // El Ejecutivo solicita (quedan llenos estos 3 campos, transacción pasa
    // a Estado = Reactivar); después Administrador/Finanzas responde
    // (Aceptado y los campos de respuesta, o Reactivado queda igual y se
    // llenan solo los de rechazo — ver más abajo). =====

    // true = el Ejecutivo de la marca ya solicitó la reactivación de este
    // descuento (transacción pasó a Estado = Reactivar). false mientras
    // nadie la ha solicitado.
    public bool ReactivacionSolicitada { get; set; }

    public int? SolicitadoPorUsuarioId { get; set; }
    public Usuario? SolicitadoPorUsuario { get; set; }

    // Motivo obligatorio que escribe el Ejecutivo al solicitar.
    public string? ComentarioSolicitudReactivacion { get; set; }
    public DateTimeOffset? FechaSolicitudReactivacion { get; set; }

    // Respuesta de Administrador/Finanzas a la solicitud. Null mientras
    // sigue en Estado = Reactivar esperando respuesta.
    // true = aceptada (transacción -> SaldoPendiente, y Reactivado/
    //        ComentarioReactivacion/ReactivadoPorUsuarioId de arriba se
    //        llenan igual que en el flujo directo, para no duplicar
    //        historial).
    // false = rechazada (transacción regresa a Descuento; el motivo del
    //         rechazo se guarda en ComentarioRechazoReactivacion, NO en
    //         ComentarioReactivacion, porque ahí no hubo reactivación real).
    public bool? SolicitudAceptada { get; set; }

    public int? RespondidoPorUsuarioId { get; set; }
    public Usuario? RespondidoPorUsuario { get; set; }

    public string? ComentarioRechazoReactivacion { get; set; }
    public DateTimeOffset? FechaRespuestaReactivacion { get; set; }

    public DateTimeOffset FechaGeneracion { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
}

// ============================================================
// NOTA: la configuración de EF Core (mapeo de tabla, conversión de
// enums a byte, relaciones y FKs) para Transaccion, TransaccionComprobante,
// TransaccionHistorial, CorreoAdministrativo y AprobadorMarca va en
// archivos separados dentro de:
// ControlGastos.Infrastructure/Persistence/Configurations/
// (mismo patrón que ya usan MarcaConfiguration.cs, CentroCostoConfiguration.cs,
// etc. — se aplican automáticamente vía ApplyConfigurationsFromAssembly,
// no hace falta tocar OnModelCreating).
// Ver archivos: TransaccionConfiguration.cs, TransaccionComprobanteConfiguration.cs,
// TransaccionHistorialConfiguration.cs, CorreoAdministrativoConfiguration.cs,
// AprobadorMarcaConfiguration.cs
// ============================================================
