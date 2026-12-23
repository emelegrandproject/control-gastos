// ============================================================
// ARCHIVO — reemplazar en:
// ControlGastos.Api/Controllers/TransaccionesController.cs
// ============================================================
// Cambios de esta entrega (21 nov 2026):
// - Endpoint Eliminar — DELETE /transacciones/{id} — "Eliminar solicitud"
//   del propio Usuario.
// - Listar ahora acepta usuarioId y rangos de fecha (fechaCreacionDesde/
//   Hasta, fechaDepositoDesde/Hasta) — para el panel de Administrador/
//   Finanzas. ListarAsync ahora recibe un solo objeto ListarTransaccionesFiltro
//   en vez de 3 parámetros sueltos.
//
// Cambio de esta entrega (3 dic 2026, bug reportado en pruebas UI):
// - Depositar ahora pasa UsuarioIdActual a DepositarAsync, igual que ya
//   hacen Aprobar/Rechazar/Cancelar/EditarYReenviar. Antes el historial
//   registraba el depósito como hecho por el USUARIO SOLICITANTE (dueño
//   de la transacción) en vez de por el Administrador/Finanzas que en
//   realidad lo ejecutó.
//
// Cambio de esta entrega (3 dic 2026, mismo día): GET /transacciones/mi-resumen
// — indicadores de "Mi transacción" del mes en curso.
//
// Cambio de esta entrega (7 dic 2026, Caso 4 punto 5): nuevos endpoints
// PATCH /{id}/solicitar-reactivacion (rol Aprobador Ejecutivo) y
// PATCH /{id}/responder-reactivacion (rol Administrador/Finanzas) —
// reemplazan el flujo directo de /{id}/reactivar (que queda en desuso,
// sin borrar).
// ============================================================

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ControlGastos.Application.Abstractions;
using ControlGastos.Application.DTOs;

namespace ControlGastos.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TransaccionesController : ControllerBase
{
    private readonly ITransaccionService _transaccionService;

    public TransaccionesController(ITransaccionService transaccionService)
    {
        _transaccionService = transaccionService;
    }

    // Mismo patrón de claims que AuthController/JwtTokenGenerator:
    // Sub = Id del usuario, ClaimTypes.Role = nombre del rol, "marcaId" = su marca.
    private int UsuarioIdActual =>
        int.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? "0");

    private string RolActual =>
        User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    private int? MarcaIdActual =>
        int.TryParse(User.FindFirstValue("marcaId"), out var marcaId) ? marcaId : null;

    // Extraído del cuerpo de Listar() (18 dic 2026) para reutilizarlo tal
    // cual en OpcionesFiltro — ambos endpoints deben resolver el filtro
    // por rol exactamente igual, o las opciones de los dropdowns no
    // corresponderían con lo que el listado realmente puede mostrar.
    private ListarTransaccionesFiltro ConstruirFiltro(
        int? marcaId, int? estado, int? usuarioId,
        DateTimeOffset? fechaCreacionDesde, DateTimeOffset? fechaCreacionHasta,
        DateTimeOffset? fechaDepositoDesde, DateTimeOffset? fechaDepositoHasta)
    {
        // Usuario normal: solo ve las suyas (sin filtro de marca ni de
        // usuario — se ignora cualquier usuarioId que mande por query, para
        // que no pueda ver transacciones de otro usuario).
        // Aprobador (Coordinador/Ejecutivo): ve su propia marca por defecto,
        // salvo que mande otra marcaId por query y esté autorizado ahí (el
        // service AprobarAsync/RechazarAsync valida con AprobadorMarcas;
        // aquí solo se limita el listado para no mostrarle de más).
        // Administrador y Finanzas: ven todas si no mandan marcaId, y pueden
        // filtrar libremente por usuarioId (panel de Administrador/Finanzas,
        // acordado 21 nov 2026).
        var usuarioIdFiltro = RolActual == "Usuario" ? UsuarioIdActual : usuarioId;

        var marcaFiltro = marcaId;
        if (RolActual is "Aprobador Coordinador" or "Aprobador Ejecutivo" && marcaFiltro is null)
        {
            marcaFiltro = MarcaIdActual;
        }

        return new ListarTransaccionesFiltro
        {
            UsuarioId = usuarioIdFiltro,
            MarcaId = marcaFiltro,
            Estado = estado,
            FechaCreacionDesde = fechaCreacionDesde,
            FechaCreacionHasta = fechaCreacionHasta,
            FechaDepositoDesde = fechaDepositoDesde,
            FechaDepositoHasta = fechaDepositoHasta,
            // Corrección 6 dic 2026: decidido por el servidor a partir del
            // rol del token, nunca por un parámetro de la URL — un
            // Aprobador Ejecutivo no debe poder "saltarse" este filtro de
            // alcance omitiendo un query param.
            SoloRequiereEjecutivoEnSolicitada = RolActual == "Aprobador Ejecutivo"
        };
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TransaccionResponse>>> Listar(
        [FromQuery] int? marcaId,
        [FromQuery] int? estado,
        [FromQuery] int? usuarioId,
        [FromQuery] DateTimeOffset? fechaCreacionDesde,
        [FromQuery] DateTimeOffset? fechaCreacionHasta,
        [FromQuery] DateTimeOffset? fechaDepositoDesde,
        [FromQuery] DateTimeOffset? fechaDepositoHasta)
    {
        var filtro = ConstruirFiltro(marcaId, estado, usuarioId, fechaCreacionDesde, fechaCreacionHasta, fechaDepositoDesde, fechaDepositoHasta);
        return Ok(await _transaccionService.ListarAsync(filtro));
    }

    // Opciones en cascada de los 3 dropdowns (Estado, Usuario, Marca) del
    // panel de Administrador/Finanzas — mismo comportamiento que un filtro
    // de Excel/Power BI: cada lista se calcula con los MISMOS filtros que
    // ya tiene aplicados el listado, pero ignorando su propio valor (si no,
    // en cuanto eligieras un Estado, ese mismo dropdown se reduciría a una
    // sola opción). La ruta "opciones-filtro" no choca con "{id:int}"
    // porque ese segmento exige que sea numérico (18 dic 2026).
    [HttpGet("opciones-filtro")]
    public async Task<ActionResult<OpcionesFiltroTransaccionesResponse>> OpcionesFiltro(
        [FromQuery] int? marcaId,
        [FromQuery] int? estado,
        [FromQuery] int? usuarioId,
        [FromQuery] DateTimeOffset? fechaCreacionDesde,
        [FromQuery] DateTimeOffset? fechaCreacionHasta,
        [FromQuery] DateTimeOffset? fechaDepositoDesde,
        [FromQuery] DateTimeOffset? fechaDepositoHasta)
    {
        var filtro = ConstruirFiltro(marcaId, estado, usuarioId, fechaCreacionDesde, fechaCreacionHasta, fechaDepositoDesde, fechaDepositoHasta);
        return Ok(await _transaccionService.ObtenerOpcionesFiltroAsync(filtro));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TransaccionResponse>> ObtenerPorId(int id)
    {
        var transaccion = await _transaccionService.ObtenerPorIdAsync(id);
        if (transaccion is null)
        {
            return NotFound(new { mensaje = $"La Transacción con número {id} no existe." });
        }
        return Ok(transaccion);
    }

    [HttpGet("{id:int}/historial")]
    public async Task<ActionResult<IReadOnlyList<TransaccionHistorialResponse>>> ObtenerHistorial(int id)
    {
        return Ok(await _transaccionService.ObtenerHistorialAsync(id));
    }

    // Indicadores de "Mi transacción" (Cuenta Individual, Gastado, Saldo,
    // Excedente Comprobado, Remanente) del mes en curso — exclusivo del
    // propio usuario autenticado (no toma usuarioId por query: siempre es
    // el del token, igual que Crear). "mi-resumen" no colisiona con
    // "{id:int}" porque esa ruta exige que el segmento sea numérico.
    [HttpGet("mi-resumen")]
    public async Task<ActionResult<ResumenMensualResponse>> ObtenerMiResumen()
    {
        return Ok(await _transaccionService.ObtenerResumenMensualAsync(UsuarioIdActual));
    }

    [HttpPost]
    public async Task<ActionResult<TransaccionResponse>> Crear(CrearTransaccionRequest request)
    {
        var (transaccion, error) = await _transaccionService.CrearAsync(UsuarioIdActual, request);
        if (error is not null)
        {
            return BadRequest(new { mensaje = error });
        }
        return CreatedAtAction(nameof(ObtenerPorId), new { id = transaccion!.Id }, transaccion);
    }

    [HttpPatch("{id:int}/aprobar")]
    [Authorize(Roles = "Aprobador Coordinador,Aprobador Ejecutivo,Administrador")]
    public async Task<ActionResult<TransaccionResponse>> Aprobar(int id, AprobarTransaccionRequest request)
    {
        var (transaccion, error) = await _transaccionService.AprobarAsync(id, UsuarioIdActual, request);
        if (error is not null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(transaccion);
    }

    [HttpPatch("{id:int}/rechazar")]
    [Authorize(Roles = "Aprobador Coordinador,Aprobador Ejecutivo,Administrador")]
    public async Task<ActionResult<TransaccionResponse>> Rechazar(int id, RechazarTransaccionRequest request)
    {
        var (transaccion, error) = await _transaccionService.RechazarAsync(id, UsuarioIdActual, request);
        if (error is not null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(transaccion);
    }

    [HttpPatch("{id:int}/editar-reenviar")]
    public async Task<ActionResult<TransaccionResponse>> EditarYReenviar(int id, EditarYReenviarTransaccionRequest request)
    {
        var (transaccion, error) = await _transaccionService.EditarYReenviarAsync(id, UsuarioIdActual, request);
        if (error is not null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(transaccion);
    }

    // "Eliminar solicitud": el propio Usuario elimina (soft delete) su
    // solicitud mientras sigue en Solicitada. No lleva [Authorize(Roles=...)]
    // adicional porque cualquier Usuario autenticado puede eliminar LA SUYA
    // — el service ya valida la pertenencia (transaccion.UsuarioId == usuarioId).
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<TransaccionResponse>> Cancelar(int id, CancelarTransaccionRequest request)
    {
        var (transaccion, error) = await _transaccionService.CancelarAsync(id, UsuarioIdActual, request);
        if (error is not null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(transaccion);
    }

    // Administrador y Finanzas pueden depositar (rol Finanzas agregado 20 nov 2026).
    [HttpPatch("{id:int}/depositar")]
    [Authorize(Roles = "Administrador,Finanzas")]
    public async Task<ActionResult<TransaccionResponse>> Depositar(int id, DepositarTransaccionRequest request)
    {
        var (transaccion, error) = await _transaccionService.DepositarAsync(id, UsuarioIdActual, request);
        if (error is not null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(transaccion);
    }

    [HttpGet("catalogo-sat/opciones-tipo-gasto")]
    public async Task<ActionResult<OpcionesTipoGastoResponse>> ObtenerOpcionesTipoGasto([FromQuery] string claveProductoServicio)
    {
        if (string.IsNullOrWhiteSpace(claveProductoServicio))
        {
            return BadRequest(new { mensaje = "Debes indicar la clave de producto/servicio SAT." });
        }
        return Ok(await _transaccionService.ObtenerOpcionesTipoGastoAsync(claveProductoServicio));
    }

    [HttpPost("{id:int}/comprobantes")]
    public async Task<ActionResult<TransaccionResponse>> AgregarComprobante(int id, AgregarComprobanteRequest request)
    {
        var (transaccion, error) = await _transaccionService.AgregarComprobanteAsync(id, request);
        if (error is not null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(transaccion);
    }

    // Disparo manual del job de descuentos, exclusivamente para cuando el
    // job automático (programado el día 4 de cada mes) llegue a fallar.
    // Ejecuta exactamente el mismo proceso que el job automático.
    [HttpPost("jobs/aplicar-descuentos")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<AplicarDescuentosResponse>> AplicarDescuentos()
    {
        return Ok(await _transaccionService.AplicarDescuentosAsync());
    }

    // NOTA (7 dic 2026, Caso 4 punto 5): este endpoint directo queda en
    // desuso — el frontend ya no lo llama (transacciones-admin ahora usa
    // SolicitarReactivacion/ResponderReactivacion más abajo). Se conserva
    // sin borrar por si hiciera falta revertir el flujo nuevo.
    [HttpPatch("{id:int}/reactivar")]
    [Authorize(Roles = "Administrador,Finanzas")]
    public async Task<ActionResult<TransaccionResponse>> Reactivar(int id, ReactivarTransaccionRequest request)
    {
        var (transaccion, error) = await _transaccionService.ReactivarAsync(id, UsuarioIdActual, request);
        if (error is not null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(transaccion);
    }

    // El Aprobador Ejecutivo de la marca solicita que Administrador/Finanzas
    // reactiven una transacción en Estado = Descuento (Caso 4 punto 5, 7 dic
    // 2026). La transacción pasa a Estado = Reactivar, en espera de respuesta.
    [HttpPatch("{id:int}/solicitar-reactivacion")]
    [Authorize(Roles = "Aprobador Ejecutivo")]
    public async Task<ActionResult<TransaccionResponse>> SolicitarReactivacion(int id, SolicitarReactivacionRequest request)
    {
        var (transaccion, error) = await _transaccionService.SolicitarReactivacionAsync(id, UsuarioIdActual, request);
        if (error is not null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(transaccion);
    }

    // Administrador o Finanzas responden una solicitud de reactivación
    // (Estado = Reactivar): Aceptar = true pasa a SaldoPendiente, Aceptar =
    // false regresa a Descuento. Ambas respuestas requieren motivo.
    [HttpPatch("{id:int}/responder-reactivacion")]
    [Authorize(Roles = "Administrador,Finanzas")]
    public async Task<ActionResult<TransaccionResponse>> ResponderReactivacion(int id, ResponderReactivacionRequest request)
    {
        var (transaccion, error) = await _transaccionService.ResponderReactivacionAsync(id, UsuarioIdActual, request);
        if (error is not null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(transaccion);
    }

    // Historial de descuentos de nómina de la transacción (Administrador/Finanzas).
    [HttpGet("{id:int}/descuentos")]
    [Authorize(Roles = "Administrador,Finanzas")]
    public async Task<ActionResult<IReadOnlyList<TransaccionDescuentoResponse>>> ObtenerDescuentos(int id)
    {
        return Ok(await _transaccionService.ObtenerDescuentosAsync(id));
    }
}
