// ============================================================
// ARCHIVO — reemplazar en:
// ControlGastos.Application/Abstractions/ITransaccionService.cs
// ============================================================
// Cambios de esta entrega (21 nov 2026):
// - CancelarAsync — "Eliminar solicitud" del propio Usuario mientras está
//   en Solicitada.
// - ListarAsync ahora recibe un solo ListarTransaccionesFiltro en vez de
//   3 parámetros sueltos (usuarioId, marcaId, estado) — para poder agregar
//   los filtros nuevos del panel de Administrador/Finanzas sin volver a
//   cambiar la firma.
//
// Cambio de esta entrega (3 dic 2026, bug reportado en pruebas UI):
// - DepositarAsync ahora recibe depositanteUsuarioId. Antes el historial
//   de "Depósito registrado" quedaba con transaccion.UsuarioId (el
//   SOLICITANTE, dueño de la transacción) en vez de con el Id de quien en
//   realidad ejecutó el depósito (Administrador o Finanzas) — único
//   endpoint de acción que no recibía ya el Id del usuario actuante
//   (Aprobar/Rechazar/Cancelar/EditarYReenviar sí lo reciben).
//
// Cambio de esta entrega (3 dic 2026, mismo día): ObtenerResumenMensualAsync
// — los 5 indicadores de "Mi transacción" (Cuenta Individual, Gastado,
// Saldo, Excedente Comprobado, Remanente), del mes en curso.
//
// Cambio de esta entrega (7 dic 2026, Caso 4 punto 5): nuevos
// SolicitarReactivacionAsync / ResponderReactivacionAsync — reemplazan el
// flujo directo de ReactivarAsync (que queda en desuso, sin borrar).
// ============================================================

using ControlGastos.Application.DTOs;

namespace ControlGastos.Application.Abstractions;

public interface ITransaccionService
{
    // Usuario: listar las suyas. Aprobador: listar las de sus marcas.
    // Administrador/Finanzas: todas, con filtros adicionales (usuario,
    // marca, rango de FechaCreacion, rango de FechaDeposito — agregado
    // 21 nov 2026 para el panel de Administrador/Finanzas). El filtrado
    // por rol se resuelve en el controller armando el filtro.
    Task<IReadOnlyList<TransaccionResponse>> ListarAsync(ListarTransaccionesFiltro filtro);

    // Opciones en cascada de los 3 dropdowns del panel de Administrador/
    // Finanzas (Estado, Usuario, Marca) — cada lista se calcula ignorando
    // su propio filtro pero respetando los otros 2 + fechas (18 dic 2026).
    Task<OpcionesFiltroTransaccionesResponse> ObtenerOpcionesFiltroAsync(ListarTransaccionesFiltro filtro);

    Task<TransaccionResponse?> ObtenerPorIdAsync(int id);

    Task<IReadOnlyList<TransaccionHistorialResponse>> ObtenerHistorialAsync(int transaccionId);

    // Los 5 indicadores de "Mi transacción" (Cuenta Individual, Gastado,
    // Saldo, Excedente Comprobado, Remanente) del MES EN CURSO para el
    // propio usuario — mismo criterio de periodo que ObtenerCuotaDisponibleAsync.
    Task<ResumenMensualResponse> ObtenerResumenMensualAsync(int usuarioId);

    Task<(TransaccionResponse? transaccion, string? error)> CrearAsync(int usuarioId, CrearTransaccionRequest request);

    Task<(TransaccionResponse? transaccion, string? error)> AprobarAsync(int transaccionId, int aprobadorUsuarioId, AprobarTransaccionRequest request);

    Task<(TransaccionResponse? transaccion, string? error)> RechazarAsync(int transaccionId, int aprobadorUsuarioId, RechazarTransaccionRequest request);

    Task<(TransaccionResponse? transaccion, string? error)> EditarYReenviarAsync(int transaccionId, int usuarioId, EditarYReenviarTransaccionRequest request);

    // "Eliminar solicitud": soft delete, solo el dueño y solo mientras
    // Estado == Solicitada (antes de que cualquier Aprobador la toque).
    // Marca Estado = Cancelada con el comentario obligatorio del motivo, y
    // notifica por correo al Aprobador Coordinador de la marca del usuario
    // (vía IEmailService — stub hasta que haya SMTP real).
    Task<(TransaccionResponse? transaccion, string? error)> CancelarAsync(int transaccionId, int usuarioId, CancelarTransaccionRequest request);

    Task<(TransaccionResponse? transaccion, string? error)> DepositarAsync(int transaccionId, int depositanteUsuarioId, DepositarTransaccionRequest request);

    Task<OpcionesTipoGastoResponse> ObtenerOpcionesTipoGastoAsync(string claveProductoServicio);

    Task<(TransaccionResponse? transaccion, string? error)> AgregarComprobanteAsync(int transaccionId, AgregarComprobanteRequest request);

    // ===== Job de descuentos (remanente vencido) =====

    // Marca como Descuento toda transacción en SaldoPendiente cuyo
    // FechaDeposito sea de un mes anterior al mes en curso (ya tuvo todo
    // ese mes para comprobarse). La llama tanto el job automático
    // programado (día 4 de cada mes) como el disparo manual del
    // Administrador si el job automático falla.
    Task<AplicarDescuentosResponse> AplicarDescuentosAsync();

    // Administrador o Finanzas (rol Finanzas agregado 20 nov 2026). Regresa
    // una transacción de Descuento a SaldoPendiente, dejando marcado el
    // TransaccionDescuento como Reactivado con el comentario del motivo y
    // quién lo hizo.
    //
    // NOTA (7 dic 2026, Caso 4 punto 5): este flujo directo queda en
    // desuso — ver SolicitarReactivacionAsync/ResponderReactivacionAsync
    // más abajo. Se conserva la firma sin borrar por si hiciera falta
    // revertir el flujo nuevo.
    Task<(TransaccionResponse? transaccion, string? error)> ReactivarAsync(int transaccionId, int reactivadorUsuarioId, ReactivarTransaccionRequest request);

    // El Aprobador Ejecutivo de la marca solicita que Administrador/Finanzas
    // reactiven una transacción en Estado = Descuento (Caso 4 punto 5, 7 dic
    // 2026). La transacción pasa a Estado = Reactivar, en espera de respuesta.
    Task<(TransaccionResponse? transaccion, string? error)> SolicitarReactivacionAsync(int transaccionId, int solicitanteUsuarioId, SolicitarReactivacionRequest request);

    // Administrador o Finanzas responden una solicitud de reactivación
    // (Estado = Reactivar): Aceptar = true pasa a SaldoPendiente, Aceptar =
    // false regresa a Descuento. Ambas respuestas requieren motivo.
    Task<(TransaccionResponse? transaccion, string? error)> ResponderReactivacionAsync(int transaccionId, int respondidoPorUsuarioId, ResponderReactivacionRequest request);

    // Historial de descuentos de nómina de una transacción (para el panel
    // de Administrador/Finanzas).
    Task<IReadOnlyList<TransaccionDescuentoResponse>> ObtenerDescuentosAsync(int transaccionId);
}
