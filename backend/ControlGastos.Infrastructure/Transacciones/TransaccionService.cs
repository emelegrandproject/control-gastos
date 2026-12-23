// ============================================================
// ARCHIVO — reemplazar en:
// ControlGastos.Infrastructure/Transacciones/TransaccionService.cs
// (carpeta "Transacciones", hermana de "Catalogos" y "Security")
// ============================================================
// Cambios de esta entrega (1 dic 2026):
// - Usuario ya no tiene MarcaId/CompaniaId propios (ver Usuario.cs).
//   Todos los usos de usuario.MarcaId / usuarioSolicitante.MarcaId /
//   transaccion.Usuario.MarcaId pasan a resolverse vía
//   usuario.Proyecto.MarcaId, cargando el Proyecto donde antes no se
//   cargaba (.Include(u => u.Proyecto) agregado en los 3 lugares que lo
//   necesitaban: CrearAsync, AprobarAsync y NotificarCancelacionAsync;
//   EditarYReenviarAsync ya tenía el Usuario cargado vía FindAsync, así
//   que ahí se agregó una carga explícita de Proyecto.MarcaId).
// - Sin ningún otro cambio de lógica de negocio.
//
// Cambios de esta entrega (3 dic 2026, fix Caso 2 de la guía de pruebas UI):
// - ObtenerCuotaDisponibleAsync (único método tocado) corregido: antes
//   excluía del cálculo de "comprometido" las transacciones ya Cerradas,
//   lo que liberaba la cuota del usuario en el mismo mes en que cerraba
//   una transacción (bug confirmado: con CuotaIndividual = $7,000 y una
//   transacción de $3,000 ya Cerrada, una nueva solicitud de $7,000 NO se
//   marcaba ExcedePresupuesto = true como debía). Ahora la cuota es un
//   tope MENSUAL de verdad: cuenta todo lo solicitado dentro del mes en
//   curso (usando FechaDeposito si ya existe, si no FechaCreacion), sin
//   importar su estado actual — salvo Rechazada y Cancelada, que nunca
//   comprometieron dinero real. Ver el comentario completo encima del
//   método para el detalle de la regla acordada contigo.
//
// Cambios de esta entrega (5 dic 2026, Task #182 — guía de pruebas UI
// Caso 2): nuevo campo NombreAprobadorEjecutivo en TransaccionResponse,
// resuelto en ListarAsync (una sola consulta por marca, sin N+1) y
// ObtenerPorIdAsync, solo cuando RequiereAprobacionEjecutivo = true y
// aún no ha aprobado. Se usa para el aviso "Esta solicitud requiere
// también la aprobación de {nombre}" ANTES de que el Coordinador
// apruebe (antes solo existía ese nombre DESPUÉS de aprobar, dentro del
// MensajeInformativo armado en AprobarAsync). El MensajeInformativo de
// AprobarAsync también se simplificó al mismo formato corto de 2 líneas.
// ============================================================

using Microsoft.EntityFrameworkCore;
using ControlGastos.Application.Abstractions;
using ControlGastos.Application.DTOs;
using ControlGastos.Domain.Common;
using ControlGastos.Domain.Entities;
using ControlGastos.Infrastructure.Persistence;

namespace ControlGastos.Infrastructure.Transacciones;

public class TransaccionService : ITransaccionService
{
    private readonly ControlGastosDbContext _dbContext;
    private readonly IEmailService _emailService;

    public TransaccionService(ControlGastosDbContext dbContext, IEmailService emailService)
    {
        _dbContext = dbContext;
        _emailService = emailService;
    }

    // ===== Listar / Detalle =====

    // Extraído de ListarAsync (18 dic 2026) para reutilizarse también en
    // ObtenerOpcionesFiltroAsync. ignorarUsuario/ignorarMarca/ignorarEstado
    // permiten armar la cascada: cada dropdown necesita el query con TODOS
    // los filtros aplicados MENOS el suyo (si no, en cuanto eligieras un
    // Estado, el propio dropdown de Estado se reduciría a 1 sola opción).
    private IQueryable<Transaccion> ConstruirQueryFiltrado(
        ListarTransaccionesFiltro filtro,
        bool ignorarUsuario = false,
        bool ignorarMarca = false,
        bool ignorarEstado = false)
    {
        var query = _dbContext.Transacciones
            .Include(t => t.Usuario).ThenInclude(u => u.Proyecto).ThenInclude(p => p.Marca)
            .Include(t => t.CentroCosto)
            .Include(t => t.AprobadoPorCoordinador)
            .Include(t => t.AprobadoPorEjecutivo)
            .Include(t => t.RechazadoPor)
            .AsQueryable();

        if (filtro.UsuarioId.HasValue && !ignorarUsuario)
        {
            query = query.Where(t => t.UsuarioId == filtro.UsuarioId.Value);
        }

        if (filtro.MarcaId.HasValue && !ignorarMarca)
        {
            query = query.Where(t => t.Usuario.Proyecto.MarcaId == filtro.MarcaId.Value);
        }

        if (filtro.Estado.HasValue && !ignorarEstado)
        {
            query = query.Where(t => (int)t.Estado == filtro.Estado.Value);
        }

        // Corrección 6 dic 2026: el Aprobador Ejecutivo solo ve/actúa sobre
        // una transacción en Solicitada cuando RequiereAprobacionEjecutivo
        // = true — si es false, el Coordinador la aprueba directo sin que
        // el Ejecutivo participe nunca. No afecta otros estados (Aprobada,
        // Cerrada, Rechazada, etc.): ahí el Ejecutivo sigue viendo todo el
        // histórico de su marca para consulta, como ya hacía. Este filtro
        // de ALCANCE (no es un filtro que el usuario elija) se respeta
        // siempre, incluso al calcular opciones de dropdown.
        if (filtro.SoloRequiereEjecutivoEnSolicitada)
        {
            query = query.Where(t =>
                t.Estado != EstadoTransaccion.Solicitada || t.RequiereAprobacionEjecutivo);
        }

        // Rango de FechaCreacion (cuándo se solicitó).
        if (filtro.FechaCreacionDesde.HasValue)
        {
            query = query.Where(t => t.FechaCreacion >= filtro.FechaCreacionDesde.Value);
        }

        if (filtro.FechaCreacionHasta.HasValue)
        {
            query = query.Where(t => t.FechaCreacion <= filtro.FechaCreacionHasta.Value);
        }

        // Rango de FechaDeposito (cuándo se depositó; deja fuera las que
        // aún no tienen depósito si se usa este filtro).
        if (filtro.FechaDepositoDesde.HasValue)
        {
            query = query.Where(t => t.FechaDeposito != null && t.FechaDeposito >= filtro.FechaDepositoDesde.Value);
        }

        if (filtro.FechaDepositoHasta.HasValue)
        {
            query = query.Where(t => t.FechaDeposito != null && t.FechaDeposito <= filtro.FechaDepositoHasta.Value);
        }

        return query;
    }

    public async Task<IReadOnlyList<TransaccionResponse>> ListarAsync(ListarTransaccionesFiltro filtro)
    {
        var transacciones = await ConstruirQueryFiltrado(filtro)
            .OrderByDescending(t => t.FechaCreacion)
            .ToListAsync();

        var nombresEjecutivoPorMarca = await ObtenerNombresEjecutivoPorMarcaAsync(
            transacciones.Where(t => t.RequiereAprobacionEjecutivo && t.AprobadoPorEjecutivoId is null)
                .Select(t => t.Usuario.Proyecto.MarcaId));

        // Descuentos vigentes (no reactivados) de las transacciones de este
        // listado que están en Reactivar o de vuelta en Descuento — una
        // sola consulta, sin N+1. Se usan tanto para la solicitud en espera
        // (Estado = Reactivar) como para yaSolicitoReactivacion (regla:
        // solo 1 solicitud por transacción, para siempre — corrección Caso
        // 4 punto 5, 8 dic 2026).
        var idsConDescuentoVigente = transacciones
            .Where(t => t.Estado == EstadoTransaccion.Reactivar || t.Estado == EstadoTransaccion.Descuento)
            .Select(t => t.Id)
            .ToList();

        var descuentosVigentesPorTransaccion = new Dictionary<int, TransaccionDescuento>();
        if (idsConDescuentoVigente.Count > 0)
        {
            var descuentos = await _dbContext.TransaccionDescuentos
                .Include(d => d.SolicitadoPorUsuario)
                .Where(d => idsConDescuentoVigente.Contains(d.TransaccionId) && !d.Reactivado)
                .OrderByDescending(d => d.FechaGeneracion)
                .ToListAsync();

            foreach (var descuento in descuentos)
            {
                // Toma el más reciente si por algún motivo hubiera más de
                // uno vigente (no debería pasar en operación normal).
                if (!descuentosVigentesPorTransaccion.ContainsKey(descuento.TransaccionId))
                {
                    descuentosVigentesPorTransaccion[descuento.TransaccionId] = descuento;
                }
            }
        }

        return transacciones
            .Select(t =>
            {
                var descuentoVigente = descuentosVigentesPorTransaccion.GetValueOrDefault(t.Id);
                var solicitudEnEspera = t.Estado == EstadoTransaccion.Reactivar
                    && descuentoVigente is { ReactivacionSolicitada: true, SolicitudAceptada: null }
                    ? descuentoVigente
                    : null;
                return MapearAResponseSinComprobantes(
                    t,
                    ObtenerNombreEjecutivo(t, nombresEjecutivoPorMarca),
                    solicitudEnEspera,
                    descuentoVigente?.ReactivacionSolicitada ?? false);
            })
            .ToList();
    }

    // Opciones en cascada de los 3 dropdowns del panel de Administrador/
    // Finanzas (18 dic 2026). Cada lista sale de su PROPIA consulta — con
    // todos los filtros vigentes salvo el que le corresponde a esa lista —
    // para lograr el comportamiento tipo Excel/Power BI que pidió el
    // usuario: filtrar por Usuario acorta el dropdown de Estado a los
    // estados que ESE usuario realmente tiene, filtrar por Marca acorta el
    // de Usuario a los usuarios de ESA marca, etc. — pero el dropdown de
    // Estado nunca se acorta a sí mismo por el Estado ya elegido (si no,
    // en cuanto eligieras uno, solo quedaría esa opción).
    public async Task<OpcionesFiltroTransaccionesResponse> ObtenerOpcionesFiltroAsync(ListarTransaccionesFiltro filtro)
    {
        var estados = await ConstruirQueryFiltrado(filtro, ignorarEstado: true)
            .Select(t => (int)t.Estado)
            .Distinct()
            .ToListAsync();

        var usuarios = await ConstruirQueryFiltrado(filtro, ignorarUsuario: true)
            .Select(t => new { t.UsuarioId, Nombre = t.Usuario.NombreCompleto })
            .Distinct()
            .ToListAsync();

        var marcas = await ConstruirQueryFiltrado(filtro, ignorarMarca: true)
            .Select(t => new { MarcaId = t.Usuario.Proyecto.MarcaId, Nombre = t.Usuario.Proyecto.Marca.Nombre })
            .Distinct()
            .ToListAsync();

        return new OpcionesFiltroTransaccionesResponse
        {
            Estados = estados
                .OrderBy(e => e)
                .Select(e => new OpcionEstadoResponse { Valor = e })
                .ToList(),
            Usuarios = usuarios
                .OrderBy(u => u.Nombre)
                .Select(u => new OpcionUsuarioResponse { Id = u.UsuarioId, NombreCompleto = u.Nombre })
                .ToList(),
            Marcas = marcas
                .OrderBy(m => m.Nombre)
                .Select(m => new OpcionMarcaResponse { Id = m.MarcaId, Nombre = m.Nombre })
                .ToList()
        };
    }

    public async Task<TransaccionResponse?> ObtenerPorIdAsync(int id)
    {
        var transaccion = await _dbContext.Transacciones
            .Include(t => t.Usuario).ThenInclude(u => u.Proyecto).ThenInclude(p => p.Marca)
            .Include(t => t.CentroCosto)
            .Include(t => t.AprobadoPorCoordinador)
            .Include(t => t.AprobadoPorEjecutivo)
            .Include(t => t.RechazadoPor)
            .Include(t => t.Comprobantes).ThenInclude(c => c.TipoGasto)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (transaccion is null)
        {
            return null;
        }

        string? nombreEjecutivo = null;
        if (transaccion.RequiereAprobacionEjecutivo && transaccion.AprobadoPorEjecutivoId is null)
        {
            var nombresEjecutivoPorMarca = await ObtenerNombresEjecutivoPorMarcaAsync(
                new[] { transaccion.Usuario.Proyecto.MarcaId });
            nombresEjecutivoPorMarca.TryGetValue(transaccion.Usuario.Proyecto.MarcaId, out nombreEjecutivo);
        }

        TransaccionDescuento? solicitudReactivacionVigente = null;
        var yaSolicitoReactivacion = false;
        if (transaccion.Estado == EstadoTransaccion.Reactivar || transaccion.Estado == EstadoTransaccion.Descuento)
        {
            // Trae el TransaccionDescuento vigente (no reactivado) de esta
            // transacción, sin importar si ya tiene o no una solicitud —
            // así se puede calcular yaSolicitoReactivacion (regla: solo 1
            // solicitud por transacción, para siempre) tanto en Reactivar
            // como de regreso en Descuento tras un rechazo.
            var descuentoVigente = await _dbContext.TransaccionDescuentos
                .Include(d => d.SolicitadoPorUsuario)
                .Where(d => d.TransaccionId == id && !d.Reactivado)
                .OrderByDescending(d => d.FechaGeneracion)
                .FirstOrDefaultAsync();

            yaSolicitoReactivacion = descuentoVigente?.ReactivacionSolicitada ?? false;
            if (transaccion.Estado == EstadoTransaccion.Reactivar
                && descuentoVigente is { ReactivacionSolicitada: true, SolicitudAceptada: null })
            {
                solicitudReactivacionVigente = descuentoVigente;
            }
        }

        return MapearAResponse(transaccion, nombreEjecutivo, solicitudReactivacionVigente, yaSolicitoReactivacion);
    }

    // Resuelve, en una sola consulta, el nombre del Aprobador Ejecutivo de
    // cada marca de la lista (evita N+1 al mapear un listado completo).
    // Si una marca tiene más de un Ejecutivo asignado (no debería pasar en
    // la operación normal), toma cualquiera de ellos — mismo criterio que
    // ya usa AprobarAsync con FirstOrDefaultAsync.
    private async Task<Dictionary<int, string>> ObtenerNombresEjecutivoPorMarcaAsync(IEnumerable<int> marcaIds)
    {
        var idsUnicos = marcaIds.Distinct().ToList();
        if (idsUnicos.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        return await _dbContext.AprobadorMarcas
            .Include(am => am.Usuario)
            .Where(am => idsUnicos.Contains(am.MarcaId) && am.Usuario.Rol.Nombre == "Aprobador Ejecutivo")
            .GroupBy(am => am.MarcaId)
            .Select(g => new { MarcaId = g.Key, Nombre = g.First().Usuario.NombreCompleto })
            .ToDictionaryAsync(x => x.MarcaId, x => x.Nombre);
    }

    // Solo aplica el nombre cuando de verdad hace falta (requiere Ejecutivo
    // y aún no ha aprobado); en cualquier otro caso queda null, para no
    // mostrar el aviso de "falta la aprobación de..." fuera de lugar.
    private static string? ObtenerNombreEjecutivo(Transaccion t, Dictionary<int, string> nombresPorMarca)
    {
        if (!t.RequiereAprobacionEjecutivo || t.AprobadoPorEjecutivoId is not null)
        {
            return null;
        }
        return nombresPorMarca.TryGetValue(t.Usuario.Proyecto.MarcaId, out var nombre) ? nombre : null;
    }

    public async Task<IReadOnlyList<TransaccionHistorialResponse>> ObtenerHistorialAsync(int transaccionId)
    {
        return await _dbContext.TransaccionHistorial
            .Include(h => h.Usuario)
            .Where(h => h.TransaccionId == transaccionId)
            .OrderBy(h => h.FechaEvento)
            .Select(h => new TransaccionHistorialResponse
            {
                Id = h.Id,
                UsuarioId = h.UsuarioId,
                Usuario = h.Usuario.NombreCompleto,
                TipoEvento = h.TipoEvento,
                Detalle = h.Detalle,
                FechaEvento = h.FechaEvento
            })
            .ToListAsync();
    }

    // ===== Resumen mensual ("Mi transacción": Cuenta Individual, Gastado,
    // Saldo, Excedente Comprobado, Remanente) =====

    // Los 5 indicadores se acotan al MISMO mes en curso y con el MISMO
    // criterio de periodo que ya usa ObtenerCuotaDisponibleAsync para
    // decidir si una solicitud excede presupuesto (FechaDeposito si ya
    // existe, si no FechaCreacion), excluyendo siempre Rechazada y
    // Cancelada (nunca comprometieron dinero real). Un usuario pertenece
    // a un único CentroCosto fijo (confirmado 3 dic 2026), así que aquí no
    // hace falta filtrar por CentroCostoId como si pudiera tener varios.
    public async Task<ResumenMensualResponse> ObtenerResumenMensualAsync(int usuarioId)
    {
        var usuario = await _dbContext.Usuarios.FindAsync(usuarioId);
        var cuentaIndividual = usuario?.CuotaIndividual ?? 0;

        var (inicioMesEnCurso, inicioMesSiguiente) = ObtenerRangoMesEnCurso();

        var transaccionesDelMes = await _dbContext.Transacciones
            .Where(t => t.UsuarioId == usuarioId &&
                        t.Estado != EstadoTransaccion.Rechazada &&
                        t.Estado != EstadoTransaccion.Cancelada)
            .Select(t => new
            {
                t.MontoSolicitado,
                t.MontoExcedente,
                t.MontoDiferencia,
                t.TipoDiferenciaComprobacion,
                t.Estado,
                FechaPeriodo = t.FechaDeposito ?? t.FechaCreacion
            })
            .Where(t => t.FechaPeriodo >= inicioMesEnCurso && t.FechaPeriodo < inicioMesSiguiente)
            .ToListAsync();

        var gastado = transaccionesDelMes.Sum(t => t.MontoSolicitado);

        var excedenteComprobado = transaccionesDelMes
            .Where(t => t.TipoDiferenciaComprobacion == Domain.Entities.TipoDiferenciaComprobacion.Excedente)
            .Sum(t => t.MontoExcedente ?? 0);

        var remanente = transaccionesDelMes
            .Where(t => t.TipoDiferenciaComprobacion == Domain.Entities.TipoDiferenciaComprobacion.Remanente)
            .Sum(t => t.MontoDiferencia ?? 0);

        // Nuevo indicador "Descuento" (6 dic 2026, pedido al tocar
        // mi-transaccion para el Fix de Task #186): monto a descontar de
        // nómina, acotado al mismo mes en curso que los demás indicadores,
        // pero SOLO de transacciones que ACTUALMENTE están en Estado =
        // Descuento (9) — a diferencia de "Remanente" arriba, que incluye
        // cualquier TipoDiferenciaComprobacion = Remanente sin importar el
        // estado actual.
        var descuento = transaccionesDelMes
            .Where(t => t.Estado == EstadoTransaccion.Descuento)
            .Sum(t => t.MontoDiferencia ?? 0);

        return new ResumenMensualResponse
        {
            CuentaIndividual = cuentaIndividual,
            Gastado = gastado,
            Saldo = cuentaIndividual - gastado,
            ExcedenteComprobado = excedenteComprobado,
            Remanente = remanente,
            Descuento = descuento
        };
    }

    // Rango [inicio del mes en curso, inicio del mes siguiente) en la
    // misma zona horaria que FechaMexico.Ahora() — extraído como helper
    // para que ObtenerCuotaDisponibleAsync y ObtenerResumenMensualAsync
    // usen exactamente el mismo cálculo de periodo sin duplicarlo.
    private static (DateTimeOffset inicioMesEnCurso, DateTimeOffset inicioMesSiguiente) ObtenerRangoMesEnCurso()
    {
        var ahora = FechaMexico.Ahora();
        var inicioMesEnCurso = new DateTimeOffset(ahora.Year, ahora.Month, 1, 0, 0, 0, ahora.Offset);
        return (inicioMesEnCurso, inicioMesEnCurso.AddMonths(1));
    }

    // ===== Crear =====

    public async Task<(TransaccionResponse? transaccion, string? error)> CrearAsync(int usuarioId, CrearTransaccionRequest request)
    {
        var usuario = await _dbContext.Usuarios
            .Include(u => u.Proyecto)
            .FirstOrDefaultAsync(u => u.Id == usuarioId);
        if (usuario is null)
        {
            return (null, "Usuario no encontrado.");
        }

        if (usuario.CentroCostoId is null)
        {
            return (null, "No tienes un Centro de Costo asignado; contacta al Administrador.");
        }

        // Regla de exclusión mutua: no puede tener otra transacción abierta
        // (cualquier estado distinto de Comprobada/Cerrada/Rechazada-definitiva/
        // Cancelada). Bug corregido 5 dic 2026: Cancelada no estaba excluida
        // aquí, así que una transacción que el propio usuario había eliminado
        // (soft delete, "Eliminar solicitud") seguía bloqueando la creación
        // de una nueva, como si todavía estuviera en proceso.
        var transaccionAbierta = await _dbContext.Transacciones
            .Where(t => t.UsuarioId == usuarioId &&
                        t.Estado != EstadoTransaccion.Comprobada &&
                        t.Estado != EstadoTransaccion.Cerrada &&
                        t.Estado != EstadoTransaccion.Cancelada &&
                        !(t.Estado == EstadoTransaccion.Rechazada && t.PermiteEditarYReenviar == false))
            .OrderByDescending(t => t.FechaCreacion)
            .FirstOrDefaultAsync();

        if (transaccionAbierta is not null)
        {
            return (null, $"Ya tienes una **{DescripcionTipo(transaccionAbierta.TipoTransaccion)}** en proceso, con el **número de transacción {transaccionAbierta.Id}**.\nDebes comprobarla (o esperar resolución) antes de crear una nueva.");
        }

        var cuotaDisponible = await ObtenerCuotaDisponibleAsync(usuario.Id, usuario.CentroCostoId.Value);
        var excedePresupuesto = request.MontoSolicitado > cuotaDisponible;

        var marca = await _dbContext.Marcas.FindAsync(usuario.Proyecto.MarcaId);
        var requiereSegundaPorToggle = marca?.RequiereSegundaAprobacion ?? false;

        var transaccion = new Transaccion
        {
            TipoTransaccion = request.TipoTransaccion,
            Estado = EstadoTransaccion.Solicitada,
            UsuarioId = usuario.Id,
            CentroCostoId = usuario.CentroCostoId.Value,
            MontoSolicitado = request.MontoSolicitado,
            MontoComprobado = 0,
            ExcedePresupuesto = excedePresupuesto,
            RequiereAprobacionEjecutivo = excedePresupuesto || requiereSegundaPorToggle,
            Justificacion = request.Justificacion,
            FechaCreacion = FechaMexico.Ahora()
        };

        _dbContext.Transacciones.Add(transaccion);
        await _dbContext.SaveChangesAsync();

        await RegistrarHistorialAsync(transaccion.Id, usuario.Id, TipoEventoTransaccion.Creada,
            $"{DescripcionTipo(transaccion.TipoTransaccion)} por ${request.MontoSolicitado:N2}.");

        return (await ObtenerPorIdAsync(transaccion.Id), null);
    }

    // ===== Aprobar =====

    public async Task<(TransaccionResponse? transaccion, string? error)> AprobarAsync(int transaccionId, int aprobadorUsuarioId, AprobarTransaccionRequest request)
    {
        var transaccion = await _dbContext.Transacciones.FindAsync(transaccionId);
        if (transaccion is null)
        {
            return (null, $"La Transacción con número {transaccionId} no existe.");
        }

        if (transaccion.Estado != EstadoTransaccion.Solicitada)
        {
            return (null, "Solo se pueden aprobar transacciones en estado Solicitada.");
        }

        var aprobador = await _dbContext.Usuarios.Include(u => u.Rol).FirstOrDefaultAsync(u => u.Id == aprobadorUsuarioId);
        if (aprobador is null)
        {
            return (null, "Aprobador no encontrado.");
        }

        var usuarioSolicitante = await _dbContext.Usuarios
            .Include(u => u.Proyecto)
            .FirstOrDefaultAsync(u => u.Id == transaccion.UsuarioId);
        var esDeSuMarca = await _dbContext.AprobadorMarcas
            .AnyAsync(am => am.UsuarioId == aprobadorUsuarioId && am.MarcaId == usuarioSolicitante!.Proyecto.MarcaId);

        if (!esDeSuMarca)
        {
            return (null, "No tienes asignada la marca de este usuario; no puedes aprobar esta transacción.");
        }

        var montoAprobado = request.MontoAprobado ?? transaccion.MontoSolicitado;
        var esCoordinador = aprobador.Rol.Nombre == "Aprobador Coordinador";
        var esEjecutivo = aprobador.Rol.Nombre == "Aprobador Ejecutivo";

        if (!esCoordinador && !esEjecutivo && aprobador.Rol.Nombre != "Administrador")
        {
            return (null, "Tu rol no tiene permiso para aprobar transacciones.");
        }

        // Si la transacción excede la cuota del usuario, el Coordinador no
        // puede dar la aprobación final por sí solo: la transacción pasa a
        // requerir la aprobación del Ejecutivo. Antes esto "no hacía nada"
        // (el Coordinador podía marcar AprobadoPorCoordinadorId sin aviso);
        // ahora se le informa explícitamente por qué no avanzó a Aprobada.
        if (esCoordinador && transaccion.RequiereAprobacionEjecutivo && transaccion.AprobadoPorCoordinadorId is null)
        {
            var ejecutivoDeLaMarca = await _dbContext.AprobadorMarcas
                .Include(am => am.Usuario)
                .Where(am => am.MarcaId == usuarioSolicitante!.Proyecto.MarcaId && am.Usuario.Rol.Nombre == "Aprobador Ejecutivo")
                .Select(am => am.Usuario)
                .FirstOrDefaultAsync();

            transaccion.AprobadoPorCoordinadorId = aprobadorUsuarioId;
            transaccion.FechaAprobacionCoordinador = FechaMexico.Ahora();
            transaccion.MontoAprobado = montoAprobado;
            transaccion.FechaActualizacion = FechaMexico.Ahora();
            await _dbContext.SaveChangesAsync();

            var nombreEjecutivo = ejecutivoDeLaMarca?.NombreCompleto ?? "el Ejecutivo asignado a esta marca";
            await RegistrarHistorialAsync(transaccion.Id, aprobadorUsuarioId, TipoEventoTransaccion.Aprobada,
                "Aprobación de Coordinador registrada; pendiente aprobación de Ejecutivo.");

            // No es un error (la aprobación del Coordinador SÍ se guardó):
            // se devuelve éxito (error = null) con un MensajeInformativo en
            // la propia TransaccionResponse — antes esto pasaba en silencio
            // sin ningún aviso de que faltaba la aprobación del Ejecutivo.
            //
            // Formato acordado 5 dic 2026 (Task #182): mismo texto corto de 2
            // líneas que se muestra ANTES de aprobar en la vista "revisar" del
            // modal — \n se interpreta como salto de línea en el frontend.
            var transaccionActualizada = await ObtenerPorIdAsync(transaccion.Id);
            if (transaccionActualizada is not null)
            {
                transaccionActualizada.MensajeInformativo =
                    $"Esta solicitud requiere también la aprobación de **{nombreEjecutivo}**.\nPor exceder el monto de su cuota individual.";
            }
            return (transaccionActualizada, null);
        }

        // Regla nueva (acordada 19 nov 2026): si la Marca exige segunda
        // aprobación (RequiereAprobacionEjecutivo = true, ya sea por exceder
        // cuota o por el toggle de la Marca), el Ejecutivo SOLO puede aprobar
        // si el Coordinador ya aprobó antes — salvo que el Coordinador de esa
        // marca esté marcado Ausente = true, en cuyo caso se le permite al
        // Ejecutivo aprobar directo.
        if (esEjecutivo && transaccion.RequiereAprobacionEjecutivo && transaccion.AprobadoPorCoordinadorId is null)
        {
            var coordinadorDeLaMarca = await _dbContext.AprobadorMarcas
                .Include(am => am.Usuario)
                .Where(am => am.MarcaId == usuarioSolicitante!.Proyecto.MarcaId && am.Usuario.Rol.Nombre == "Aprobador Coordinador")
                .Select(am => am.Usuario)
                .FirstOrDefaultAsync();

            var coordinadorAusente = coordinadorDeLaMarca?.Ausente ?? false;
            if (!coordinadorAusente)
            {
                return (null, "Esta transacción todavía no tiene la aprobación del Aprobador Coordinador; no puedes aprobarla como Ejecutivo hasta que él apruebe primero (salvo que el Coordinador esté marcado como Ausente).");
            }
        }

        if ((esCoordinador || aprobador.Rol.Nombre == "Administrador") && transaccion.AprobadoPorCoordinadorId is null)
        {
            transaccion.AprobadoPorCoordinadorId = aprobadorUsuarioId;
            transaccion.FechaAprobacionCoordinador = FechaMexico.Ahora();
        }
        else if (esEjecutivo && transaccion.AprobadoPorEjecutivoId is null)
        {
            transaccion.AprobadoPorEjecutivoId = aprobadorUsuarioId;
            transaccion.FechaAprobacionEjecutivo = FechaMexico.Ahora();
        }
        else
        {
            return (null, "Esta transacción ya cuenta con tu nivel de aprobación.");
        }

        transaccion.MontoAprobado = montoAprobado;

        var faltaAprobacionEjecutivo = transaccion.RequiereAprobacionEjecutivo && transaccion.AprobadoPorEjecutivoId is null;
        var faltaAprobacionCoordinador = transaccion.AprobadoPorCoordinadorId is null;

        if (!faltaAprobacionCoordinador && !faltaAprobacionEjecutivo)
        {
            transaccion.Estado = EstadoTransaccion.Aprobada;
        }

        transaccion.FechaActualizacion = FechaMexico.Ahora();
        await _dbContext.SaveChangesAsync();

        await RegistrarHistorialAsync(transaccion.Id, aprobadorUsuarioId, TipoEventoTransaccion.Aprobada,
            transaccion.Estado == EstadoTransaccion.Aprobada
                ? $"Aprobación completa por ${montoAprobado:N2}."
                : "Aprobación de Coordinador registrada; pendiente aprobación de Ejecutivo.");

        return (await ObtenerPorIdAsync(transaccion.Id), null);
    }

    // ===== Rechazar =====

    public async Task<(TransaccionResponse? transaccion, string? error)> RechazarAsync(int transaccionId, int aprobadorUsuarioId, RechazarTransaccionRequest request)
    {
        var transaccion = await _dbContext.Transacciones.FindAsync(transaccionId);
        if (transaccion is null)
        {
            return (null, $"La Transacción con número {transaccionId} no existe.");
        }

        if (transaccion.Estado != EstadoTransaccion.Solicitada)
        {
            return (null, "Solo se pueden rechazar transacciones en estado Solicitada.");
        }

        transaccion.Estado = EstadoTransaccion.Rechazada;
        transaccion.RechazadoPorId = aprobadorUsuarioId;
        transaccion.FechaRechazo = FechaMexico.Ahora();
        transaccion.MotivoRechazo = request.MotivoRechazo;
        transaccion.PermiteEditarYReenviar = request.PermiteEditarYReenviar;
        transaccion.FechaActualizacion = FechaMexico.Ahora();

        await _dbContext.SaveChangesAsync();

        await RegistrarHistorialAsync(transaccion.Id, aprobadorUsuarioId, TipoEventoTransaccion.Rechazada,
            $"Motivo: {request.MotivoRechazo}. {(request.PermiteEditarYReenviar ? "Puede editarse y reenviarse." : "Rechazo definitivo; debe crear una nueva.")}");

        // TODO (pendiente SMTP real): notificar por correo a Usuario, Aprobador y área administrativa.

        return (await ObtenerPorIdAsync(transaccion.Id), null);
    }

    // ===== Editar y reenviar (folio rechazado, con permiso del aprobador) =====

    public async Task<(TransaccionResponse? transaccion, string? error)> EditarYReenviarAsync(int transaccionId, int usuarioId, EditarYReenviarTransaccionRequest request)
    {
        var transaccion = await _dbContext.Transacciones
            .Include(t => t.RechazadoPor)
            .FirstOrDefaultAsync(t => t.Id == transaccionId);
        if (transaccion is null)
        {
            return (null, $"La Transacción con número {transaccionId} no existe.");
        }

        if (transaccion.UsuarioId != usuarioId)
        {
            return (null, "Esta transacción no te pertenece.");
        }

        if (transaccion.Estado != EstadoTransaccion.Rechazada)
        {
            return (null, "Solo se pueden editar y reenviar transacciones rechazadas.");
        }

        if (transaccion.PermiteEditarYReenviar != true)
        {
            var nombreAprobador = transaccion.RechazadoPor?.NombreCompleto ?? "El aprobador";
            return (null, $"El aprobador **{nombreAprobador}** no permitió editar y reenviar esta transacción, por el siguiente motivo: **{transaccion.MotivoRechazo}**.\nDebes crear una nueva.");
        }

        var usuario = await _dbContext.Usuarios
            .Include(u => u.Proyecto)
            .FirstOrDefaultAsync(u => u.Id == usuarioId);
        var cuotaDisponible = await ObtenerCuotaDisponibleAsync(usuarioId, transaccion.CentroCostoId);
        var excedePresupuesto = request.MontoSolicitado > cuotaDisponible;

        var marca = await _dbContext.Marcas.FindAsync(usuario!.Proyecto.MarcaId);
        var requiereSegundaPorToggle = marca?.RequiereSegundaAprobacion ?? false;

        // Reinicia el flujo de aprobación desde cero, conservando el historial
        // de rechazo (no se borra MotivoRechazo/RechazadoPorId: queda como
        // rastro de que este folio fue corregido tras un rechazo).
        // La Justificacion ORIGINAL (de la solicitud inicial) nunca se toca;
        // la justificación corregida va en JustificacionEditar aparte.
        transaccion.MontoSolicitado = request.MontoSolicitado;
        transaccion.JustificacionEditar = request.Justificacion;
        transaccion.Estado = EstadoTransaccion.Solicitada;
        transaccion.ExcedePresupuesto = excedePresupuesto;
        transaccion.RequiereAprobacionEjecutivo = excedePresupuesto || requiereSegundaPorToggle;
        transaccion.AprobadoPorCoordinadorId = null;
        transaccion.FechaAprobacionCoordinador = null;
        transaccion.AprobadoPorEjecutivoId = null;
        transaccion.FechaAprobacionEjecutivo = null;
        transaccion.MontoAprobado = null;
        transaccion.FechaActualizacion = FechaMexico.Ahora();

        await _dbContext.SaveChangesAsync();

        await RegistrarHistorialAsync(transaccion.Id, usuarioId, TipoEventoTransaccion.EditadaYReenviada,
            $"Corregida tras rechazo (motivo original: {transaccion.MotivoRechazo}) y reenviada por ${request.MontoSolicitado:N2}.");

        // TODO (pendiente SMTP real): notificar por correo a Usuario, Aprobador y área administrativa.

        return (await ObtenerPorIdAsync(transaccion.Id), null);
    }

    // ===== Eliminar solicitud (soft delete, solo el dueño, solo Solicitada) =====

    // El Usuario elimina su propia solicitud mientras sigue en Solicitada
    // (antes de que cualquier Aprobador la toque). No se borra físicamente:
    // queda como Estado = Cancelada, con el motivo en ComentarioCancelacion,
    // para no perder el rastro. Notifica por correo al Aprobador Coordinador
    // de la marca del usuario (acordado 21 nov 2026) — vía IEmailService,
    // que hoy solo deja constancia en el log hasta que haya SMTP real.
    public async Task<(TransaccionResponse? transaccion, string? error)> CancelarAsync(int transaccionId, int usuarioId, CancelarTransaccionRequest request)
    {
        var transaccion = await _dbContext.Transacciones
            .Include(t => t.Usuario).ThenInclude(u => u.Proyecto)
            .FirstOrDefaultAsync(t => t.Id == transaccionId);

        if (transaccion is null)
        {
            return (null, $"La Transacción con número {transaccionId} no existe.");
        }

        if (transaccion.UsuarioId != usuarioId)
        {
            return (null, "Esta transacción no te pertenece.");
        }

        if (transaccion.Estado != EstadoTransaccion.Solicitada)
        {
            return (null, "Solo puedes eliminar una solicitud mientras está en estado Solicitada (todavía sin aprobar ni rechazar).");
        }

        transaccion.Estado = EstadoTransaccion.Cancelada;
        transaccion.ComentarioCancelacion = request.ComentarioCancelacion;
        transaccion.FechaCancelacion = FechaMexico.Ahora();
        transaccion.FechaActualizacion = FechaMexico.Ahora();

        await _dbContext.SaveChangesAsync();

        await RegistrarHistorialAsync(transaccion.Id, usuarioId, TipoEventoTransaccion.Cancelada,
            $"Eliminada por el propio usuario. Motivo: {request.ComentarioCancelacion}");

        await NotificarCancelacionAsync(transaccion, request.ComentarioCancelacion);

        return (await ObtenerPorIdAsync(transaccion.Id), null);
    }

    private async Task NotificarCancelacionAsync(Transaccion transaccion, string comentario)
    {
        // Mismo criterio que AprobarAsync para encontrar al Aprobador
        // Coordinador de la marca del usuario dueño de la transacción.
        var coordinadorDeLaMarca = await _dbContext.AprobadorMarcas
            .Include(am => am.Usuario)
            .Where(am => am.MarcaId == transaccion.Usuario.Proyecto.MarcaId && am.Usuario.Rol.Nombre == "Aprobador Coordinador")
            .Select(am => am.Usuario)
            .FirstOrDefaultAsync();

        if (coordinadorDeLaMarca is null || string.IsNullOrWhiteSpace(coordinadorDeLaMarca.CorreoCorporativo))
        {
            return;
        }

        var asunto = $"Transacción #{transaccion.Id} eliminada por el usuario";
        var cuerpo = $"El usuario {transaccion.Usuario.NombreCompleto} eliminó su solicitud de transacción #{transaccion.Id} " +
                     $"(estaba en Solicitada, por ${transaccion.MontoSolicitado:N2}).\n\nMotivo: {comentario}\n\n" +
                     "No requiere ninguna acción de tu parte; es solo para que no la busques en tu listado de pendientes por aprobar.";

        await _emailService.EnviarAsync(coordinadorDeLaMarca.CorreoCorporativo, asunto, cuerpo);
    }

    // ===== Depositar =====

    // Corregido (3 dic 2026, bug reportado en pruebas UI): el historial
    // registraba este evento con transaccion.UsuarioId (el SOLICITANTE,
    // dueño de la transacción) en vez de con el Id de quien realmente
    // ejecutó el depósito (Administrador o Finanzas) — era el único
    // endpoint de acción que no recibía el Id del usuario actuante.
    public async Task<(TransaccionResponse? transaccion, string? error)> DepositarAsync(int transaccionId, int depositanteUsuarioId, DepositarTransaccionRequest request)
    {
        var transaccion = await _dbContext.Transacciones.FindAsync(transaccionId);
        if (transaccion is null)
        {
            return (null, $"La Transacción con número {transaccionId} no existe.");
        }

        if (transaccion.Estado != EstadoTransaccion.Aprobada)
        {
            return (null, "Solo se pueden depositar transacciones en estado Aprobada.");
        }

        transaccion.MontoDepositado = request.MontoDepositado;
        transaccion.Estado = EstadoTransaccion.Depositada;
        transaccion.FechaDeposito = FechaMexico.Ahora();
        transaccion.FechaActualizacion = FechaMexico.Ahora();

        await _dbContext.SaveChangesAsync();

        await RegistrarHistorialAsync(transaccion.Id, depositanteUsuarioId, TipoEventoTransaccion.Depositada,
            $"Depósito registrado por ${request.MontoDepositado:N2}.");

        return (await ObtenerPorIdAsync(transaccion.Id), null);
    }

    // ===== Comprobación: consulta de opciones de Tipo de Gasto =====

    public async Task<OpcionesTipoGastoResponse> ObtenerOpcionesTipoGastoAsync(string claveProductoServicio)
    {
        var opciones = await _dbContext.CatalogoProductosSAT
            .Include(p => p.TipoDeGasto)
            .Where(p => p.ClaveProductoServicio == claveProductoServicio && p.Activo)
            .Select(p => new OpcionTipoGastoResponse
            {
                CatalogoProductosSatId = p.Id,
                TipoDeGastoId = p.TipoDeGastoId,
                TipoDeGasto = p.TipoDeGasto.Nombre
            })
            .ToListAsync();

        return new OpcionesTipoGastoResponse
        {
            ClaveProductoServicio = claveProductoServicio,
            ExisteEnCatalogo = opciones.Count > 0,
            Opciones = opciones
        };
    }

    // ===== Comprobación: agregar comprobante =====

    // Tipo de Gasto fijo para comprobantes de devolución de Remanente
    // (no se homologan contra el catálogo SAT). Ver nota en AgregarComprobanteAsync.
    private const int TipoGastoIdRemanente = 30;

    public async Task<(TransaccionResponse? transaccion, string? error)> AgregarComprobanteAsync(int transaccionId, AgregarComprobanteRequest request)
    {
        var transaccion = await _dbContext.Transacciones.FindAsync(transaccionId);
        if (transaccion is null)
        {
            return (null, $"La Transacción con número {transaccionId} no existe.");
        }

        // Un comprobante de Remanente (devolución del dinero sobrante) NO es
        // un CFDI: no se homologa contra el catálogo SAT, no necesita
        // ClaveProductoServicio ni Uuid. El Total SÍ lo captura el usuario
        // (monto que realmente depositó) — regla actualizada el 4 dic 2026,
        // ver AgregarComprobanteRemanenteAsync para la lógica de
        // comprobación parcial/total.
        if (request.TipoComprobante == TipoComprobante.Remanente)
        {
            return await AgregarComprobanteRemanenteAsync(transaccion, request);
        }

        // SaldoPendiente se incluye porque el usuario puede decidir seguir
        // comprobando con otro comprobante real (clave SAT + Uuid) en vez
        // de usar el botón Remanente, si todavía tiene cómo comprobar lo
        // que falta (regla acordada el 19 nov 2026). Descuento NO se
        // incluye a propósito: el módulo de comprobación queda bloqueado
        // para el usuario en cuanto el job marca la transacción como
        // Descuento; solo el Administrador puede desbloquearla (ReactivarAsync),
        // lo que la regresa a SaldoPendiente (regla acordada 20 nov 2026).
        var estadosValidos = new[] { EstadoTransaccion.Depositada, EstadoTransaccion.PendienteCatalogoSat, EstadoTransaccion.SaldoPendiente };
        if (!estadosValidos.Contains(transaccion.Estado))
        {
            if (transaccion.Estado == EstadoTransaccion.Descuento)
            {
                return (null, $"La Transacción {transaccion.Id} está bloqueada para comprobación: el remanente pasó a Descuento de nómina por no comprobarse dentro del plazo. Solo el Administrador puede desbloquearla.");
            }

            return (null, "Solo se pueden agregar comprobantes a transacciones Depositadas, Pendientes de catálogo SAT o con Saldo pendiente.");
        }

        // Si la transacción venía de PendienteCatalogoSat, ya existe un
        // TransaccionComprobante guardado con CatalogoProductosSatId/TipoGastoId
        // en null (el que se dejó pendiente). Hay que REUTILIZAR ese mismo
        // registro (mismo Uuid, mismo folio fiscal) en vez de insertar uno
        // nuevo: el Uuid es único por comprobante real y reinsertar otro
        // registro con el mismo Uuid viola UX_TransaccionComprobantes_Uuid.
        TransaccionComprobante? comprobanteExistente = null;
        if (transaccion.Estado == EstadoTransaccion.PendienteCatalogoSat)
        {
            comprobanteExistente = await _dbContext.TransaccionComprobantes
                .Where(c => c.TransaccionId == transaccionId && c.CatalogoProductosSatId == null)
                .OrderByDescending(c => c.FechaCreacion)
                .FirstOrDefaultAsync();
        }

        // Validación de Uuid duplicado (agregada 3 dic 2026, bug reportado en
        // pruebas UI): antes, si el usuario subía un CFDI cuyo Uuid ya estaba
        // registrado en CUALQUIER OTRA transacción del sistema (por ejemplo,
        // al reintentar comprobar con el mismo archivo por error), el INSERT
        // fallaba hasta llegar a SQL Server con un
        // DbUpdateException/SqlException crudo (violación del índice único
        // UX_TransaccionComprobantes_Uuid), que el usuario veía como un
        // error 500 genérico sin explicación. Ahora se valida ANTES del
        // insert y se devuelve un mensaje de negocio claro, identificando la
        // transacción original (folio + marca + proyecto) para ubicar el
        // duplicado más rápido.
        //
        // Se excluye explícitamente comprobanteExistente?.Id: si ya había un
        // comprobante pendiente de homologar en ESTA MISMA transacción
        // (PendienteCatalogoSat) y el usuario reenvía el mismo Uuid para
        // completarlo, es el caso normal de reintento/corrección, no un
        // duplicado real — ese registro se reutiliza (ver bloque de abajo),
        // no se rechaza.
        //
        // request.Uuid y TransaccionComprobante.Uuid son ambos Guid? — se
        // comparan directamente. Si request.Uuid viene null (vacío), no hay
        // nada que comparar: se omite esta validación de negocio y queda la
        // restricción UNIQUE de SQL Server como última red de seguridad.
        if (request.Uuid is not null)
        {
            var comprobanteConMismoUuid = await _dbContext.TransaccionComprobantes
                .Include(c => c.Transaccion).ThenInclude(t => t.Usuario).ThenInclude(u => u.Proyecto).ThenInclude(p => p.Marca)
                .Where(c => c.Uuid == request.Uuid && (comprobanteExistente == null || c.Id != comprobanteExistente.Id))
                .FirstOrDefaultAsync();

            if (comprobanteConMismoUuid is not null)
            {
                var transaccionOriginal = comprobanteConMismoUuid.Transaccion;
                var marcaOriginal = transaccionOriginal.Usuario.Proyecto.Marca?.Nombre ?? "marca desconocida";
                var proyectoOriginal = transaccionOriginal.Usuario.Proyecto.Nombre;

                // Formato con \n: el diálogo de "Agregar comprobante" (y en
                // general el frontend) muestra este mensaje respetando los
                // saltos de línea y resaltando en negrita real las etiquetas
                // fijas "Transacción:"/"Marca:"/"Proyecto:" — ver
                // transaccion-comprobante-dialog.html/.ts de esta misma entrega.
                return (null, $"Este comprobante (UUID {request.Uuid})\n" +
                              "ya fue registrado anteriormente en el sistema; no se puede usar el mismo CFDI dos veces.\n" +
                              "Ya está asociado a:\n" +
                              $"Transacción: {transaccionOriginal.Id}\n" +
                              $"Marca: {marcaOriginal}\n" +
                              $"Proyecto: {proyectoOriginal}.");
            }
        }

        // Homologación contra el catálogo SAT.
        var opcionesCatalogo = await _dbContext.CatalogoProductosSAT
            .Where(p => p.ClaveProductoServicio == request.ClaveProductoServicio && p.Activo)
            .ToListAsync();

        if (opcionesCatalogo.Count == 0)
        {
            // No existe la clave en el catálogo: queda pendiente, sin perder
            // nada de lo ya digitado/subido.
            if (comprobanteExistente is not null)
            {
                // Ya había un comprobante pendiente para esta misma clave:
                // actualizamos sus datos (por si el usuario los corrigió) en
                // vez de insertar un registro nuevo.
                comprobanteExistente.TipoComprobante = request.TipoComprobante;
                comprobanteExistente.RutaArchivoXml = request.RutaArchivoXml;
                comprobanteExistente.RutaArchivoPdf = request.RutaArchivoPdf;
                comprobanteExistente.RutaArchivoFichas = request.RutaArchivoFichas;
                comprobanteExistente.Uuid = request.Uuid;
                comprobanteExistente.RfcEmisor = request.RfcEmisor;
                comprobanteExistente.NombreEmisor = request.NombreEmisor;
                comprobanteExistente.RfcReceptor = request.RfcReceptor;
                comprobanteExistente.NombreReceptor = request.NombreReceptor;
                comprobanteExistente.ClaveProductoServicio = request.ClaveProductoServicio;
                comprobanteExistente.Subtotal = request.Subtotal;
                comprobanteExistente.Total = request.Total;
                comprobanteExistente.TotalImpuestosTrasladados = request.TotalImpuestosTrasladados;
                comprobanteExistente.ImporteIva = request.ImporteIva;
                comprobanteExistente.TasaIva = request.TasaIva;
            }
            else
            {
                // Primer intento real: el comprobante SÍ se guarda (con
                // CatalogoProductosSatId y TipoGastoId en NULL), para que al
                // reintentar no se vuelva a pedir todo desde cero.
                var comprobantePendiente = new TransaccionComprobante
                {
                    TransaccionId = transaccionId,
                    TipoComprobante = request.TipoComprobante,
                    RutaArchivoXml = request.RutaArchivoXml,
                    RutaArchivoPdf = request.RutaArchivoPdf,
                    Uuid = request.Uuid,
                    RfcEmisor = request.RfcEmisor,
                    NombreEmisor = request.NombreEmisor,
                    RfcReceptor = request.RfcReceptor,
                    NombreReceptor = request.NombreReceptor,
                    ClaveProductoServicio = request.ClaveProductoServicio,
                    Subtotal = request.Subtotal,
                    Total = request.Total,
                    TotalImpuestosTrasladados = request.TotalImpuestosTrasladados,
                    ImporteIva = request.ImporteIva,
                    TasaIva = request.TasaIva,
                    CatalogoProductosSatId = null,
                    TipoGastoId = null,
                    FechaCreacion = FechaMexico.Ahora()
                };

                _dbContext.TransaccionComprobantes.Add(comprobantePendiente);
            }

            transaccion.Estado = EstadoTransaccion.PendienteCatalogoSat;
            transaccion.FechaActualizacion = FechaMexico.Ahora();

            await _dbContext.SaveChangesAsync();

            await RegistrarHistorialAsync(transaccionId, transaccion.UsuarioId, TipoEventoTransaccion.Comprobada,
                $"Comprobante recibido, pero la clave SAT {request.ClaveProductoServicio} no existe en el catálogo. Pendiente de que el Administrador la agregue.");

            return (await ObtenerPorIdAsync(transaccionId), null);
        }

        int? catalogoProductosSatId;
        int? tipoGastoId;

        if (opcionesCatalogo.Count == 1)
        {
            catalogoProductosSatId = opcionesCatalogo[0].Id;
            tipoGastoId = opcionesCatalogo[0].TipoDeGastoId;
        }
        else
        {
            if (request.TipoGastoIdElegido is null)
            {
                return (null, "Esta clave de producto/servicio SAT tiene más de un Tipo de Gasto posible; debes elegir uno (consulta primero las opciones disponibles).");
            }

            var elegido = opcionesCatalogo.FirstOrDefault(o => o.TipoDeGastoId == request.TipoGastoIdElegido.Value);
            if (elegido is null)
            {
                var tipoGastoElegidoNombre = await _dbContext.TipoDeGasto
                    .Where(tg => tg.Id == request.TipoGastoIdElegido.Value)
                    .Select(tg => tg.Nombre)
                    .FirstOrDefaultAsync() ?? $"Id {request.TipoGastoIdElegido.Value}";

                return (null, $"El Tipo de Gasto elegido no es una opción válida para esta clave SAT, lo que intentas comprobar es tipo de gasto **{tipoGastoElegidoNombre}** con la clave SAT **{request.ClaveProductoServicio}**.");
            }

            catalogoProductosSatId = elegido.Id;
            tipoGastoId = elegido.TipoDeGastoId;
        }

        TransaccionComprobante comprobante;

        if (comprobanteExistente is not null)
        {
            // Ya existía un comprobante pendiente (mismo Uuid/folio real):
            // lo completamos con la homologación SAT en vez de duplicarlo.
            comprobanteExistente.TipoComprobante = request.TipoComprobante;
            comprobanteExistente.RutaArchivoXml = request.RutaArchivoXml;
            comprobanteExistente.RutaArchivoPdf = request.RutaArchivoPdf;
            comprobanteExistente.RutaArchivoFichas = request.RutaArchivoFichas;
            comprobanteExistente.Uuid = request.Uuid;
            comprobanteExistente.RfcEmisor = request.RfcEmisor;
            comprobanteExistente.NombreEmisor = request.NombreEmisor;
            comprobanteExistente.RfcReceptor = request.RfcReceptor;
            comprobanteExistente.NombreReceptor = request.NombreReceptor;
            comprobanteExistente.ClaveProductoServicio = request.ClaveProductoServicio;
            comprobanteExistente.Subtotal = request.Subtotal;
            comprobanteExistente.Total = request.Total;
            comprobanteExistente.TotalImpuestosTrasladados = request.TotalImpuestosTrasladados;
            comprobanteExistente.ImporteIva = request.ImporteIva;
            comprobanteExistente.TasaIva = request.TasaIva;
            comprobanteExistente.CatalogoProductosSatId = catalogoProductosSatId;
            comprobanteExistente.TipoGastoId = tipoGastoId;

            comprobante = comprobanteExistente;
        }
        else
        {
            comprobante = new TransaccionComprobante
            {
                TransaccionId = transaccionId,
                TipoComprobante = request.TipoComprobante,
                RutaArchivoXml = request.RutaArchivoXml,
                RutaArchivoPdf = request.RutaArchivoPdf,
                Uuid = request.Uuid,
                RfcEmisor = request.RfcEmisor,
                NombreEmisor = request.NombreEmisor,
                RfcReceptor = request.RfcReceptor,
                NombreReceptor = request.NombreReceptor,
                ClaveProductoServicio = request.ClaveProductoServicio,
                Subtotal = request.Subtotal,
                Total = request.Total,
                TotalImpuestosTrasladados = request.TotalImpuestosTrasladados,
                ImporteIva = request.ImporteIva,
                TasaIva = request.TasaIva,
                CatalogoProductosSatId = catalogoProductosSatId,
                TipoGastoId = tipoGastoId,
                FechaCreacion = FechaMexico.Ahora()
            };

            _dbContext.TransaccionComprobantes.Add(comprobante);
        }

        // Recalcular el total comprobado y la diferencia contra lo depositado.
        // (EF Core ya refleja en memoria el valor nuevo de Total para el
        // comprobante reutilizado, así que el SumAsync sobre lo ya guardado
        // en BD más este Total, cuando es un registro nuevo, sigue siendo
        // correcto; cuando se reutiliza un comprobante existente, su Total
        // anterior era el mismo que ahora se vuelve a sumar una sola vez,
        // porque el registro pendiente nunca contó como "Comprobado".)
        var totalComprobadoPrevio = await _dbContext.TransaccionComprobantes
            .Where(c => c.TransaccionId == transaccionId
                        && c.TipoComprobante == TipoComprobante.Comprobacion
                        && c.Id != comprobante.Id)
            .SumAsync(c => c.Total ?? 0);

        var nuevoTotalComprobado = request.TipoComprobante == TipoComprobante.Comprobacion
            ? totalComprobadoPrevio + (request.Total ?? 0)
            : totalComprobadoPrevio;

        transaccion.MontoComprobado = nuevoTotalComprobado;
        transaccion.Estado = EstadoTransaccion.Comprobada;
        transaccion.FechaComprobacion = FechaMexico.Ahora();
        transaccion.FechaActualizacion = FechaMexico.Ahora();

        var montoDepositado = transaccion.MontoDepositado ?? 0;

        if (nuevoTotalComprobado > montoDepositado)
        {
            transaccion.TipoDiferenciaComprobacion = Domain.Entities.TipoDiferenciaComprobacion.Excedente;
            transaccion.MontoExcedente = nuevoTotalComprobado - montoDepositado;
            transaccion.MontoDiferencia = 0;
        }
        else if (nuevoTotalComprobado < montoDepositado)
        {
            transaccion.TipoDiferenciaComprobacion = Domain.Entities.TipoDiferenciaComprobacion.Remanente;
            transaccion.MontoDiferencia = montoDepositado - nuevoTotalComprobado;
            transaccion.MontoExcedente = 0;
            // Regla acordada el 18 nov 2026 (Caso 03 de los 5 casos): cuando
            // queda remanente sin comprobar, la transacción NO se queda
            // indefinidamente en Comprobada — pasa a SaldoPendiente hasta
            // que se agregue el comprobante de devolución del remanente
            // (TipoComprobante.Remanente, ver AgregarComprobanteRemanenteAsync)
            // o hasta que el usuario termine de comprobarlo con otro
            // comprobante real (ver estadosValidos arriba).
            transaccion.Estado = EstadoTransaccion.SaldoPendiente;
        }
        else
        {
            transaccion.TipoDiferenciaComprobacion = Domain.Entities.TipoDiferenciaComprobacion.SinDiferencia;
            transaccion.MontoDiferencia = 0;
            transaccion.MontoExcedente = 0;
        }

        await _dbContext.SaveChangesAsync();

        await RegistrarHistorialAsync(transaccionId, transaccion.UsuarioId, TipoEventoTransaccion.Comprobada,
            $"Comprobante agregado por ${request.Total:N2}. Total comprobado: ${nuevoTotalComprobado:N2}.");

        await CerrarSiProcedeAsync(transaccion);

        return (await ObtenerPorIdAsync(transaccionId), null);
    }

    // ===== Comprobación: devolución de Remanente (sin homologación SAT) =====
    //
    // Cambio de esta entrega (4 dic 2026): el usuario captura el monto que
    // realmente depositó (request.Total), porque Finanzas puede confirmar
    // después que la imagen de evidencia corresponde a un monto distinto
    // al MontoDiferencia pendiente. Reglas acordadas:
    // - Monto capturado < pendiente → comprobación PARCIAL: se crea un
    //   nuevo registro en TransaccionComprobantes por ese monto, se resta
    //   del MontoDiferencia pendiente, y la transacción SIGUE en
    //   SaldoPendiente para que el usuario suba otra evidencia por el
    //   restante (puede repetirse varias veces hasta llegar a $0).
    // - Monto capturado >= pendiente → se acepta tal cual (no se trunca ni
    //   se reparte el excedente a ningún otro campo: el usuario decidió
    //   explícitamente no usar MontoExcedente para esto), MontoDiferencia
    //   queda en $0 y la transacción pasa a Comprobada.
    private async Task<(TransaccionResponse? transaccion, string? error)> AgregarComprobanteRemanenteAsync(Transaccion transaccion, AgregarComprobanteRequest request)
    {
        // El botón "Remanente" solo aplica a transacciones con saldo
        // pendiente de devolver; se incluye también Comprobada por
        // compatibilidad con folios que quedaron así antes de este cambio.
        var estadosValidos = new[] { EstadoTransaccion.SaldoPendiente, EstadoTransaccion.Comprobada };
        if (!estadosValidos.Contains(transaccion.Estado))
        {
            return (null, "Solo se puede registrar la devolución de Remanente en una transacción con Saldo pendiente de comprobar.");
        }

        if (transaccion.TipoDiferenciaComprobacion != Domain.Entities.TipoDiferenciaComprobacion.Remanente
            || transaccion.MontoDiferencia is null or <= 0)
        {
            return (null, "Esta transacción no tiene un remanente pendiente de devolver.");
        }

        // La evidencia de Remanente (foto del depósito) viaja en su propio
        // campo RutaArchivoFichas — no en RutaArchivoPdf, que es para el
        // PDF del CFDI de una comprobación normal (cambio 4 dic 2026).
        if (string.IsNullOrWhiteSpace(request.RutaArchivoFichas))
        {
            return (null, "Debes adjuntar la evidencia (imagen) de la devolución del dinero sobrante.");
        }

        if (request.Total is null or <= 0)
        {
            return (null, "Debes capturar el monto que depositaste como devolución del remanente.");
        }

        var remanentePendiente = transaccion.MontoDiferencia.Value;
        var montoCapturado = request.Total.Value;
        var esComprobacionFinal = montoCapturado >= remanentePendiente;

        // Corrección 6 dic 2026 (bug reportado en pruebas UI, "COMPROBAR
        // REMANENTE"): cuando el monto que el usuario captura/sube excede
        // el remanente que de verdad estaba pendiente (ej. remanente de
        // $396 pero se sube/captura un comprobante de $400), lo que se
        // guarda en TransaccionComprobantes.Total — y lo que se suma a
        // MontoComprobado — es el REMANENTE real ($396), no el monto
        // capturado ($400). El excedente de esos $4 no se registra en
        // ningún lado (no es un "excedente comprobado" real, el usuario
        // solo depositó de más al devolver el dinero). Esto aplica
        // ÚNICAMENTE a este caso de excedente en Remanente — la
        // comprobación parcial (monto MENOR al pendiente) no cambia.
        var montoAGuardar = esComprobacionFinal ? remanentePendiente : montoCapturado;

        var comprobanteRemanente = new TransaccionComprobante
        {
            TransaccionId = transaccion.Id,
            TipoComprobante = TipoComprobante.Remanente,
            // Sin XML/PDF ni Uuid/ClaveProductoServicio: no es un CFDI.
            RutaArchivoXml = null,
            RutaArchivoPdf = null,
            RutaArchivoFichas = request.RutaArchivoFichas,
            Uuid = null,
            ClaveProductoServicio = null,
            Total = montoAGuardar,
            TipoGastoId = TipoGastoIdRemanente,
            CatalogoProductosSatId = null,
            FechaCreacion = FechaMexico.Ahora()
        };

        _dbContext.TransaccionComprobantes.Add(comprobanteRemanente);
        transaccion.MontoComprobado += montoAGuardar;
        transaccion.FechaActualizacion = FechaMexico.Ahora();

        string mensajeHistorial;
        if (esComprobacionFinal)
        {
            // El remanente queda saldado con su monto real ($396 en el
            // ejemplo), no con lo capturado de más ($400) — se descarta el
            // excedente, no se guarda en ningún campo.
            transaccion.TipoDiferenciaComprobacion = Domain.Entities.TipoDiferenciaComprobacion.SinDiferencia;
            transaccion.MontoDiferencia = 0;
            transaccion.Estado = EstadoTransaccion.Comprobada;
            mensajeHistorial = $"Remanente devuelto por ${montoAGuardar:N2}. Saldo pendiente quedó en $0.00.";
        }
        else
        {
            // Comprobación parcial: resta del pendiente y deja la
            // transacción abierta para completar el resto después.
            var restante = remanentePendiente - montoCapturado;
            transaccion.MontoDiferencia = restante;
            mensajeHistorial = $"Devolución parcial de Remanente por ${montoCapturado:N2}. Saldo pendiente de devolver: ${restante:N2}.";
        }

        await _dbContext.SaveChangesAsync();

        await RegistrarHistorialAsync(transaccion.Id, transaccion.UsuarioId, TipoEventoTransaccion.RemanenteComprobado,
            mensajeHistorial);

        if (esComprobacionFinal)
        {
            await CerrarSiProcedeAsync(transaccion);
        }

        return (await ObtenerPorIdAsync(transaccion.Id), null);
    }

    // ===== Job de descuentos (remanente vencido) =====

    // Regla acordada el 20 nov 2026: NO son "3 días desde el depósito".
    // Cada transacción tiene TODO el mes de su FechaDeposito para
    // comprobarse (si nació en un mes pero se depositó en otro, el plazo
    // corre a partir del mes del DEPÓSITO, no del nacimiento). El job
    // corre una sola vez al mes, el día 4, y revisa qué sigue en
    // SaldoPendiente cuyo FechaDeposito sea de un mes ANTERIOR al mes en
    // curso (las del mes en curso todavía no vencen, siguen teniendo todo
    // ese mes). La llama tanto el scheduler automático como el endpoint
    // manual del Administrador (mismo proceso en ambos casos).
    public async Task<AplicarDescuentosResponse> AplicarDescuentosAsync()
    {
        var ahora = FechaMexico.Ahora();
        var primerDiaMesEnCurso = new DateTimeOffset(ahora.Year, ahora.Month, 1, 0, 0, 0, ahora.Offset);

        var transaccionesVencidas = await _dbContext.Transacciones
            .Where(t => t.Estado == EstadoTransaccion.SaldoPendiente
                        && t.FechaDeposito != null
                        && t.FechaDeposito < primerDiaMesEnCurso)
            .ToListAsync();

        var idsMarcadas = new List<int>();

        foreach (var transaccion in transaccionesVencidas)
        {
            var montoRemanente = transaccion.MontoDiferencia ?? 0;

            transaccion.Estado = EstadoTransaccion.Descuento;
            transaccion.FechaActualizacion = ahora;

            _dbContext.TransaccionDescuentos.Add(new TransaccionDescuento
            {
                TransaccionId = transaccion.Id,
                UsuarioId = transaccion.UsuarioId,
                MontoDescuento = montoRemanente,
                DescuentoAplicado = false,
                Reactivado = false,
                ComentarioReactivacion = null,
                FechaGeneracion = ahora,
                FechaCreacion = ahora
            });

            await RegistrarHistorialAsync(transaccion.Id, transaccion.UsuarioId, TipoEventoTransaccion.MarcadaParaDescuento,
                $"Remanente de ${montoRemanente:N2} no se comprobó dentro del mes del depósito; se generó descuento de nómina. Módulo de comprobación bloqueado hasta que Administrador o Finanzas la reactive.");

            idsMarcadas.Add(transaccion.Id);
        }

        await _dbContext.SaveChangesAsync();

        return new AplicarDescuentosResponse
        {
            TransaccionesMarcadas = idsMarcadas.Count,
            TransaccionesIds = idsMarcadas,
            FechaEjecucion = ahora
        };
    }

    // ===== Reactivar (Descuento -> SaldoPendiente, solo Administrador) =====

    // Reactiva Administrador o Finanzas (acordado 20 nov 2026, ambos roles
    // comparten este permiso). reactivadorUsuarioId se guarda en el
    // TransaccionDescuento (ReactivadoPorUsuarioId) para saber quién fue.
    public async Task<(TransaccionResponse? transaccion, string? error)> ReactivarAsync(int transaccionId, int reactivadorUsuarioId, ReactivarTransaccionRequest request)
    {
        var transaccion = await _dbContext.Transacciones.FindAsync(transaccionId);
        if (transaccion is null)
        {
            return (null, $"La Transacción con número {transaccionId} no existe.");
        }

        if (transaccion.Estado != EstadoTransaccion.Descuento)
        {
            return (null, "Solo se pueden reactivar transacciones en estado Descuento.");
        }

        // El TransaccionDescuento vigente es el más reciente que todavía no
        // se marcó como Reactivado (nunca se reutiliza uno ya reactivado:
        // si la transacción vuelve a vencer más adelante, se genera uno
        // NUEVO en la siguiente corrida del job).
        var descuentoVigente = await _dbContext.TransaccionDescuentos
            .Where(d => d.TransaccionId == transaccionId && !d.Reactivado)
            .OrderByDescending(d => d.FechaGeneracion)
            .FirstOrDefaultAsync();

        if (descuentoVigente is null)
        {
            return (null, "No se encontró el registro de descuento vigente para esta transacción.");
        }

        descuentoVigente.Reactivado = true;
        descuentoVigente.ComentarioReactivacion = request.ComentarioReactivacion;
        descuentoVigente.ReactivadoPorUsuarioId = reactivadorUsuarioId;

        // Regresa a SaldoPendiente: MontoDiferencia queda igual (el usuario
        // sigue comprobando el mismo remanente pendiente, con el botón
        // Remanente o con otro comprobante real).
        transaccion.Estado = EstadoTransaccion.SaldoPendiente;
        transaccion.FechaActualizacion = FechaMexico.Ahora();

        await _dbContext.SaveChangesAsync();

        var reactivador = await _dbContext.Usuarios.FindAsync(reactivadorUsuarioId);
        var nombreReactivador = reactivador?.NombreCompleto ?? "Administrador/Finanzas";

        await RegistrarHistorialAsync(transaccion.Id, reactivadorUsuarioId, TipoEventoTransaccion.ReactivadaPorAdministrador,
            $"Reactivada por {nombreReactivador}: {request.ComentarioReactivacion}");

        return (await ObtenerPorIdAsync(transaccion.Id), null);
    }

    // ===== Solicitud de reactivación (Caso 4, punto 5 — 7 dic 2026) =====
    // Reemplaza el flujo directo de arriba: el Ejecutivo SOLICITA (con
    // motivo obligatorio) y Administrador/Finanzas responden después.

    public async Task<(TransaccionResponse? transaccion, string? error)> SolicitarReactivacionAsync(
        int transaccionId, int solicitanteUsuarioId, SolicitarReactivacionRequest request)
    {
        var transaccion = await _dbContext.Transacciones
            .Include(t => t.Usuario).ThenInclude(u => u.Proyecto)
            .FirstOrDefaultAsync(t => t.Id == transaccionId);
        if (transaccion is null)
        {
            return (null, $"La Transacción con número {transaccionId} no existe.");
        }

        if (transaccion.Estado != EstadoTransaccion.Descuento)
        {
            return (null, "Solo se puede solicitar reactivación de transacciones en estado Descuento.");
        }

        // Mismo criterio de alcance que AprobarAsync/RechazarAsync: el
        // Ejecutivo solo puede actuar sobre transacciones de SU marca.
        var esDeSuMarca = await _dbContext.AprobadorMarcas
            .AnyAsync(am => am.UsuarioId == solicitanteUsuarioId && am.MarcaId == transaccion.Usuario.Proyecto.MarcaId);
        if (!esDeSuMarca)
        {
            return (null, "No tienes asignada la marca de este usuario; no puedes solicitar la reactivación de esta transacción.");
        }

        var descuentoVigente = await _dbContext.TransaccionDescuentos
            .Where(d => d.TransaccionId == transaccionId && !d.Reactivado)
            .OrderByDescending(d => d.FechaGeneracion)
            .FirstOrDefaultAsync();

        if (descuentoVigente is null)
        {
            return (null, "No se encontró el registro de descuento vigente para esta transacción.");
        }

        // Corrección Caso 4 punto 5 (8 dic 2026): antes solo bloqueaba una
        // solicitud PENDIENTE (SolicitudAceptada is null), por lo que tras
        // un rechazo (SolicitudAceptada = false) el Ejecutivo podía volver
        // a solicitar — generando un ciclo de solicitar/rechazar sin fin.
        // Regla acordada: solo se permite 1 solicitud por transacción, para
        // siempre, sin importar si ya fue aceptada o rechazada.
        if (descuentoVigente.ReactivacionSolicitada)
        {
            return (null, descuentoVigente.SolicitudAceptada is null
                ? "Ya existe una solicitud de reactivación pendiente de respuesta para esta transacción."
                : "Esta transacción ya tuvo una solicitud de reactivación; solo se permite una por transacción.");
        }

        var ahora = FechaMexico.Ahora();

        descuentoVigente.ReactivacionSolicitada = true;
        descuentoVigente.SolicitadoPorUsuarioId = solicitanteUsuarioId;
        descuentoVigente.ComentarioSolicitudReactivacion = request.ComentarioSolicitud;
        descuentoVigente.FechaSolicitudReactivacion = ahora;
        // Limpia cualquier respuesta previa (p. ej. si ya se había rechazado
        // una solicitud anterior sobre este mismo descuento vigente — vuelve
        // a quedar en espera con la nueva solicitud).
        descuentoVigente.SolicitudAceptada = null;
        descuentoVigente.RespondidoPorUsuarioId = null;
        descuentoVigente.ComentarioRechazoReactivacion = null;
        descuentoVigente.FechaRespuestaReactivacion = null;

        transaccion.Estado = EstadoTransaccion.Reactivar;
        transaccion.FechaActualizacion = ahora;

        await _dbContext.SaveChangesAsync();

        var solicitante = await _dbContext.Usuarios.FindAsync(solicitanteUsuarioId);
        var nombreSolicitante = solicitante?.NombreCompleto ?? "el Aprobador Ejecutivo";

        await RegistrarHistorialAsync(transaccion.Id, solicitanteUsuarioId, TipoEventoTransaccion.SolicitudReactivacion,
            $"Reactivación solicitada por {nombreSolicitante}: {request.ComentarioSolicitud}");

        return (await ObtenerPorIdAsync(transaccion.Id), null);
    }

    public async Task<(TransaccionResponse? transaccion, string? error)> ResponderReactivacionAsync(
        int transaccionId, int respondidoPorUsuarioId, ResponderReactivacionRequest request)
    {
        var transaccion = await _dbContext.Transacciones.FindAsync(transaccionId);
        if (transaccion is null)
        {
            return (null, $"La Transacción con número {transaccionId} no existe.");
        }

        if (transaccion.Estado != EstadoTransaccion.Reactivar)
        {
            return (null, "Solo se pueden responder solicitudes de reactivación en estado Reactivar.");
        }

        var descuentoVigente = await _dbContext.TransaccionDescuentos
            .Where(d => d.TransaccionId == transaccionId && d.ReactivacionSolicitada && d.SolicitudAceptada == null)
            .OrderByDescending(d => d.FechaSolicitudReactivacion)
            .FirstOrDefaultAsync();

        if (descuentoVigente is null)
        {
            return (null, "No se encontró una solicitud de reactivación pendiente para esta transacción.");
        }

        var ahora = FechaMexico.Ahora();
        var respondedor = await _dbContext.Usuarios.FindAsync(respondidoPorUsuarioId);
        var nombreRespondedor = respondedor?.NombreCompleto ?? "Administrador/Finanzas";

        descuentoVigente.SolicitudAceptada = request.Aceptar;
        descuentoVigente.RespondidoPorUsuarioId = respondidoPorUsuarioId;
        descuentoVigente.FechaRespuestaReactivacion = ahora;

        if (request.Aceptar)
        {
            // Misma mecánica que el flujo directo (ReactivarAsync): queda
            // reflejado en Reactivado/ComentarioReactivacion/
            // ReactivadoPorUsuarioId para no duplicar historial de
            // reactivaciones exitosas.
            descuentoVigente.Reactivado = true;
            descuentoVigente.ComentarioReactivacion = request.Comentario;
            descuentoVigente.ReactivadoPorUsuarioId = respondidoPorUsuarioId;

            transaccion.Estado = EstadoTransaccion.SaldoPendiente;
            transaccion.FechaActualizacion = ahora;

            await _dbContext.SaveChangesAsync();

            await RegistrarHistorialAsync(transaccion.Id, respondidoPorUsuarioId, TipoEventoTransaccion.ReactivacionAceptada,
                $"Reactivación aceptada por {nombreRespondedor}: {request.Comentario}");
        }
        else
        {
            descuentoVigente.ComentarioRechazoReactivacion = request.Comentario;

            transaccion.Estado = EstadoTransaccion.Descuento;
            transaccion.FechaActualizacion = ahora;

            await _dbContext.SaveChangesAsync();

            await RegistrarHistorialAsync(transaccion.Id, respondidoPorUsuarioId, TipoEventoTransaccion.ReactivacionRechazada,
                $"Reactivación rechazada por {nombreRespondedor}: {request.Comentario}");
        }

        return (await ObtenerPorIdAsync(transaccion.Id), null);
    }

    // Historial de descuentos de nómina de una transacción (para el panel
    // de Administrador/Finanzas): monto, si ya se aplicó, y si se
    // reactivó (por quién y con qué comentario). Orden más reciente primero.
    public async Task<IReadOnlyList<TransaccionDescuentoResponse>> ObtenerDescuentosAsync(int transaccionId)
    {
        return await _dbContext.TransaccionDescuentos
            .AsNoTracking()
            .Include(d => d.ReactivadoPorUsuario)
            .Include(d => d.SolicitadoPorUsuario)
            .Include(d => d.RespondidoPorUsuario)
            .Where(d => d.TransaccionId == transaccionId)
            .OrderByDescending(d => d.FechaGeneracion)
            .Select(d => new TransaccionDescuentoResponse
            {
                Id = d.Id,
                MontoDescuento = d.MontoDescuento,
                DescuentoAplicado = d.DescuentoAplicado,
                Reactivado = d.Reactivado,
                ReactivadoPorUsuario = d.ReactivadoPorUsuario != null ? d.ReactivadoPorUsuario.NombreCompleto : null,
                ComentarioReactivacion = d.ComentarioReactivacion,
                FechaGeneracion = d.FechaGeneracion,
                ReactivacionSolicitada = d.ReactivacionSolicitada,
                SolicitadoPorUsuario = d.SolicitadoPorUsuario != null ? d.SolicitadoPorUsuario.NombreCompleto : null,
                ComentarioSolicitudReactivacion = d.ComentarioSolicitudReactivacion,
                FechaSolicitudReactivacion = d.FechaSolicitudReactivacion,
                SolicitudAceptada = d.SolicitudAceptada,
                RespondidoPorUsuario = d.RespondidoPorUsuario != null ? d.RespondidoPorUsuario.NombreCompleto : null,
                ComentarioRechazoReactivacion = d.ComentarioRechazoReactivacion,
                FechaRespuestaReactivacion = d.FechaRespuestaReactivacion
            })
            .ToListAsync();
    }

    // ===== Helpers privados =====

    private async Task CerrarSiProcedeAsync(Transaccion transaccion)
    {
        // Se cierra automáticamente cuando no hay remanente pendiente de
        // comprobar (sin diferencia, o la diferencia es un excedente que
        // ya se permitió comprobar igual). El remanente pendiente ahora se
        // refleja en el propio Estado (SaldoPendiente), así que aquí basta
        // con revisar que no siga en ese estado.
        if (transaccion.Estado != EstadoTransaccion.SaldoPendiente)
        {
            transaccion.Estado = EstadoTransaccion.Cerrada;
            transaccion.FechaCierre = FechaMexico.Ahora();
            await _dbContext.SaveChangesAsync();

            await RegistrarHistorialAsync(transaccion.Id, transaccion.UsuarioId, TipoEventoTransaccion.Cerrada,
                "Transacción cerrada.");
        }
    }

    // Corregido (2 dic 2026, Caso 2 de la guía de pruebas UI): la
    // CuotaIndividual es un tope MENSUAL que se repone cada mes calendario,
    // no un tope "mientras la transacción siga abierta". La versión
    // anterior excluía del cálculo las transacciones ya Cerradas —con la
    // intención de que "lo ya resuelto no debería seguir bloqueando"— pero
    // eso le liberaba la cuota al usuario EN EL MISMO MES en que cerró su
    // transacción, permitiendo volver a pedir el monto completo de su
    // cuota ese mismo mes (bug confirmado: Cuota $7,000, una transacción
    // de $3,000 ya Cerrada, y una nueva solicitud de $7,000 NO se marcaba
    // como excedida, porque la Cerrada ya no restaba nada).
    //
    // Regla correcta (acordada 2 dic 2026): todo lo solicitado DENTRO DEL
    // MES EN CURSO cuenta contra la cuota de ese mes, sin importar en qué
    // estado esté ahora (Solicitada, Aprobada, Depositada... o ya
    // Cerrada) — el mes pasa y la cuota se repone, pero dentro del mismo
    // mes, cerrar una transacción no "regresa" cupo. Se excluyen
    // Rechazada y Cancelada: ninguna de las dos llegó a comprometer dinero
    // real (una se rechazó antes de depositarse, la otra la eliminó el
    // propio usuario antes de que cualquier aprobador la tocara).
    //
    // "Mes en curso" para cada transacción se determina así (para no dejar
    // huecos entre las que aún no tienen depósito y las que ya lo tienen):
    // - Sin depósito todavía (Solicitada, Aprobada, Rechazada editable,
    //   etc.): se usa FechaCreacion — el compromiso nace al solicitarse.
    // - Con depósito ya registrado (Depositada, PendienteCatalogoSat,
    //   SaldoPendiente, Comprobada, Cerrada, Descuento): se usa
    //   FechaDeposito — mismo criterio que ya usa AplicarDescuentosAsync
    //   ("el plazo corre a partir del mes del depósito, no del
    //   nacimiento"), así una solicitud creada en noviembre pero
    //   depositada en diciembre compite contra la cuota de diciembre.
    private async Task<decimal> ObtenerCuotaDisponibleAsync(int usuarioId, int centroCostoId)
    {
        var usuario = await _dbContext.Usuarios.FindAsync(usuarioId);
        var cuota = usuario?.CuotaIndividual ?? 0;

        // Rango de mes extraído a ObtenerRangoMesEnCurso() (3 dic 2026) para
        // que este cálculo y ObtenerResumenMensualAsync usen exactamente el
        // mismo criterio de periodo sin duplicarlo.
        var (inicioMesEnCurso, inicioMesSiguiente) = ObtenerRangoMesEnCurso();

        var comprometido = await _dbContext.Transacciones
            .Where(t => t.UsuarioId == usuarioId &&
                        t.CentroCostoId == centroCostoId &&
                        t.Estado != EstadoTransaccion.Rechazada &&
                        t.Estado != EstadoTransaccion.Cancelada)
            .Select(t => new { t.MontoSolicitado, FechaPeriodo = t.FechaDeposito ?? t.FechaCreacion })
            .Where(t => t.FechaPeriodo >= inicioMesEnCurso && t.FechaPeriodo < inicioMesSiguiente)
            .SumAsync(t => (decimal?)t.MontoSolicitado) ?? 0;

        return cuota - comprometido;
    }

    private async Task RegistrarHistorialAsync(int transaccionId, int usuarioId, TipoEventoTransaccion tipoEvento, string? detalle)
    {
        _dbContext.TransaccionHistorial.Add(new TransaccionHistorial
        {
            TransaccionId = transaccionId,
            UsuarioId = usuarioId,
            TipoEvento = tipoEvento,
            Detalle = detalle,
            FechaEvento = FechaMexico.Ahora()
        });

        await _dbContext.SaveChangesAsync();
    }

    private static string DescripcionTipo(TipoTransaccion tipo) =>
        tipo == TipoTransaccion.SolicitudDinero ? "Solicitud de dinero" : "Reembolso";

    private TransaccionResponse MapearAResponse(
        Transaccion t,
        string? nombreAprobadorEjecutivo = null,
        TransaccionDescuento? solicitudReactivacionVigente = null,
        bool yaSolicitoReactivacion = false)
    {
        var response = MapearAResponseSinComprobantes(t, nombreAprobadorEjecutivo, solicitudReactivacionVigente, yaSolicitoReactivacion);
        response.Comprobantes = t.Comprobantes.Select(c => new TransaccionComprobanteResponse
        {
            Id = c.Id,
            TipoComprobante = c.TipoComprobante,
            RutaArchivoXml = c.RutaArchivoXml,
            RutaArchivoPdf = c.RutaArchivoPdf,
            RutaArchivoFichas = c.RutaArchivoFichas,
            Uuid = c.Uuid,
            RfcEmisor = c.RfcEmisor,
            NombreEmisor = c.NombreEmisor,
            RfcReceptor = c.RfcReceptor,
            NombreReceptor = c.NombreReceptor,
            ClaveProductoServicio = c.ClaveProductoServicio,
            Subtotal = c.Subtotal,
            Total = c.Total,
            TotalImpuestosTrasladados = c.TotalImpuestosTrasladados,
            ImporteIva = c.ImporteIva,
            TasaIva = c.TasaIva,
            TipoGastoId = c.TipoGastoId,
            TipoGasto = c.TipoGasto?.Nombre,
            FechaCreacion = c.FechaCreacion
        }).ToList();

        return response;
    }

    private static TransaccionResponse MapearAResponseSinComprobantes(
        Transaccion t,
        string? nombreAprobadorEjecutivo = null,
        TransaccionDescuento? solicitudReactivacionVigente = null,
        bool yaSolicitoReactivacion = false)
    {
        string? claveSatPendiente = null;
        if (t.Estado == EstadoTransaccion.PendienteCatalogoSat)
        {
            claveSatPendiente = t.Comprobantes?
                .Where(c => c.CatalogoProductosSatId == null)
                .OrderByDescending(c => c.FechaCreacion)
                .Select(c => c.ClaveProductoServicio)
                .FirstOrDefault();
        }

        return new TransaccionResponse
        {
            Id = t.Id,
            TipoTransaccion = t.TipoTransaccion,
            Estado = t.Estado,
            UsuarioId = t.UsuarioId,
            Usuario = t.Usuario?.NombreCompleto ?? string.Empty,
            // Agregado 18 dic 2026, para el filtro de Marca y sus opciones
            // en cascada (mismo origen que el resto del service: Usuario →
            // Proyecto → Marca — requiere .ThenInclude(p => p.Marca) en el
            // query, ya agregado en ConstruirQueryFiltrado).
            MarcaId = t.Usuario?.Proyecto?.MarcaId ?? 0,
            Marca = t.Usuario?.Proyecto?.Marca?.Nombre ?? string.Empty,
            CentroCostoId = t.CentroCostoId,
            CentroCosto = t.CentroCosto?.Nombre ?? string.Empty,
            MontoSolicitado = t.MontoSolicitado,
            MontoAprobado = t.MontoAprobado,
            MontoDepositado = t.MontoDepositado,
            MontoComprobado = t.MontoComprobado,
            TipoDiferenciaComprobacion = t.TipoDiferenciaComprobacion,
            MontoDiferencia = t.MontoDiferencia,
            MontoExcedente = t.MontoExcedente,
            ExcedePresupuesto = t.ExcedePresupuesto,
            RequiereAprobacionEjecutivo = t.RequiereAprobacionEjecutivo,
            Justificacion = t.Justificacion,
            JustificacionEditar = t.JustificacionEditar,
            TransaccionOrigenId = t.TransaccionOrigenId,
            AprobadoPorCoordinador = t.AprobadoPorCoordinador?.NombreCompleto,
            FechaAprobacionCoordinador = t.FechaAprobacionCoordinador,
            AprobadoPorEjecutivo = t.AprobadoPorEjecutivo?.NombreCompleto,
            FechaAprobacionEjecutivo = t.FechaAprobacionEjecutivo,
            NombreAprobadorEjecutivo = nombreAprobadorEjecutivo,
            RechazadoPor = t.RechazadoPor?.NombreCompleto,
            FechaRechazo = t.FechaRechazo,
            MotivoRechazo = t.MotivoRechazo,
            PermiteEditarYReenviar = t.PermiteEditarYReenviar,
            ClaveProductoServicioPendiente = claveSatPendiente,
            FechaDeposito = t.FechaDeposito,
            FechaComprobacion = t.FechaComprobacion,
            FechaCierre = t.FechaCierre,
            ComentarioCancelacion = t.ComentarioCancelacion,
            FechaCancelacion = t.FechaCancelacion,
            FechaCreacion = t.FechaCreacion,
            SolicitadoReactivacionPor = solicitudReactivacionVigente?.SolicitadoPorUsuario?.NombreCompleto,
            ComentarioSolicitudReactivacion = solicitudReactivacionVigente?.ComentarioSolicitudReactivacion,
            FechaSolicitudReactivacion = solicitudReactivacionVigente?.FechaSolicitudReactivacion,
            YaSolicitoReactivacion = yaSolicitoReactivacion
        };
    }
}
