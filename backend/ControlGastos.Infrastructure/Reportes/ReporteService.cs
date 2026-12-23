// ============================================================
// ARCHIVO NUEVO — crear en:
// ControlGastos.Infrastructure/Reportes/ReporteService.cs
// (carpeta nueva "Reportes", junto a la carpeta "Transacciones" que ya
// existe con TransaccionService.cs — mismo patrón de organización).
// Ajusta el namespace de ControlGastosDbContext si en tu proyecto vive en
// otra ruta distinta a ControlGastos.Infrastructure.Persistence.
// ============================================================
// Módulo 5 — Reportes y dashboard (19 dic 2026). Entrega 1 de 2.
//
// Reutiliza EXACTAMENTE el mismo criterio de "Gastado" que ya usa
// TransaccionService.ObtenerResumenMensualAsync (confirmado 19 dic 2026):
// suma de MontoSolicitado de transacciones no Rechazada/Cancelada, usando
// FechaDeposito ?? FechaCreacion como fecha del periodo. Así los números
// de estos reportes siempre cuadran con los de "Mi transacción".
//
// A diferencia de ObtenerResumenMensualAsync (que siempre usa el mes EN
// CURSO), aquí el periodo es elegible: mes+año, o un rango libre
// fechaDesde/fechaHasta que gana si se manda.
// ============================================================

using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using ControlGastos.Application.Abstractions;
using ControlGastos.Application.DTOs;
using ControlGastos.Domain.Common;
using ControlGastos.Domain.Entities;
using ControlGastos.Infrastructure.Persistence;

namespace ControlGastos.Infrastructure.Reportes;

public class ReporteService : IReporteService
{
    private readonly ControlGastosDbContext _dbContext;

    public ReporteService(ControlGastosDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Resuelve el rango [inicioPeriodo, finPeriodo) a partir del filtro:
    // 1) fechaDesde/fechaHasta si se mandan (rango libre, GANA sobre mes/año).
    // 2) mes+año si se mandan ambos (selector de mes, cualquier mes del pasado).
    // 3) SOLO año (sin mes) — corregido 19 dic 2026: antes caía al mes en
    //    curso aunque se mandara un año distinto, por lo que un reporte con
    //    ?anio=2026 solo traía diciembre en vez de los 12 meses del año.
    //    Ahora "solo año" trae el AÑO COMPLETO (1 ene – 1 ene siguiente).
    // 4) Si no se manda nada, el mes en curso (mismo default que Mi transacción).
    private static (DateTimeOffset inicio, DateTimeOffset fin) ResolverPeriodo(FiltroReporte filtro)
    {
        if (filtro.FechaDesde.HasValue && filtro.FechaHasta.HasValue)
        {
            return (filtro.FechaDesde.Value, filtro.FechaHasta.Value);
        }

        var ahora = FechaMexico.Ahora();

        if (filtro.Anio.HasValue && !filtro.Mes.HasValue)
        {
            var inicioAnio = new DateTimeOffset(filtro.Anio.Value, 1, 1, 0, 0, 0, ahora.Offset);
            return (inicioAnio, inicioAnio.AddYears(1));
        }

        var anio = filtro.Anio ?? ahora.Year;
        var mes = filtro.Mes ?? ahora.Month;

        var inicioMes = new DateTimeOffset(anio, mes, 1, 0, 0, 0, ahora.Offset);
        return (inicioMes, inicioMes.AddMonths(1));
    }

    private static readonly string[] NombresMeses =
    {
        "enero", "febrero", "marzo", "abril", "mayo", "junio",
        "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
    };

    // Texto legible del periodo/filtro aplicado, para la fila de resumen
    // que se agrega al final de cada export (acordado 19 dic 2026). El
    // nombre de marca se resuelve aparte en el controller (ahí ya se sabe
    // el rol y se puede consultar el catálogo de marcas si hace falta);
    // aquí solo se arma el texto del periodo.
    private static string DescribirPeriodo(FiltroReporte filtro)
    {
        if (filtro.FechaDesde.HasValue && filtro.FechaHasta.HasValue)
        {
            return $"Periodo: {filtro.FechaDesde.Value:yyyy-MM-dd} a {filtro.FechaHasta.Value:yyyy-MM-dd}";
        }

        if (filtro.Anio.HasValue && !filtro.Mes.HasValue)
        {
            return $"Periodo: Año {filtro.Anio.Value} completo";
        }

        var ahora = FechaMexico.Ahora();
        var anio = filtro.Anio ?? ahora.Year;
        var mes = filtro.Mes ?? ahora.Month;
        return $"Periodo: {NombresMeses[mes - 1]} {anio}";
    }

    // Query base compartida por los 3 reportes: transacciones del periodo,
    // excluyendo Rechazada/Cancelada (nunca comprometieron dinero real),
    // acotadas por MarcaId si el filtro trae una (el controller ya resolvió
    // el rol: Aprobador siempre trae su propia marca forzada).
    //
    // Estado/UsuarioId (20 dic 2026): filtros nuevos, opcionales. Estado
    // solo ACOTA qué transacciones entran — nunca reintroduce
    // Rechazada/Cancelada aunque se pida explícitamente ese estado, porque
    // la exclusión de arriba sigue aplicando siempre (regla de negocio fija).
    private IQueryable<Transaccion> ConstruirQueryPeriodo(FiltroReporte filtro)
    {
        var (inicio, fin) = ResolverPeriodo(filtro);

        var query = _dbContext.Transacciones
            .Include(t => t.Usuario).ThenInclude(u => u.Proyecto).ThenInclude(p => p.Marca)
            .Include(t => t.Usuario).ThenInclude(u => u.CentroCosto)
            .Where(t => t.Estado != EstadoTransaccion.Rechazada && t.Estado != EstadoTransaccion.Cancelada)
            .Where(t => (t.FechaDeposito ?? t.FechaCreacion) >= inicio && (t.FechaDeposito ?? t.FechaCreacion) < fin);

        if (filtro.MarcaId.HasValue)
        {
            query = query.Where(t => t.Usuario.Proyecto.MarcaId == filtro.MarcaId.Value);
        }

        if (filtro.Estado.HasValue)
        {
            query = query.Where(t => (int)t.Estado == filtro.Estado.Value);
        }

        if (filtro.UsuarioId.HasValue)
        {
            query = query.Where(t => t.UsuarioId == filtro.UsuarioId.Value);
        }

        return query;
    }

    // Query para TODAS las opciones de filtro (Estatus/Usuario/Marca/Mes/
    // Año), parametrizada para ignorar una dimensión a la vez — mismo
    // patrón de cascada que TransaccionService.ConstruirQueryFiltrado, pero
    // corregido 20 dic 2026: a diferencia de la primera versión, esta YA NO
    // acota por el periodo (Mes/Año) elegido en el formulario. El usuario
    // reportó que el dropdown de Estatus solo mostraba "Rechazada" (además
    // de "Todos") — la causa real era que esta query SÍ filtraba por
    // ResolverPeriodo(filtro), así que solo veía los estatus que existían
    // en el mes/año actualmente seleccionado (diciembre 2026 en su prueba),
    // no todos los que existen en la base. Ahora las opciones de TODOS los
    // dropdowns (incluyendo Mes/Año) se calculan sobre el histórico
    // completo, acotado solo por Marca/Estado/Usuario entre sí — exactamente
    // lo que el usuario pidió ("solo lo que está escrito en la base").
    //
    // SÍ sigue excluyendo siempre Rechazada/Cancelada de las opciones de
    // Estatus/Usuario/Marca (regla de negocio: el reporte de Centros de
    // Costo/Usuarios jamás los suma), salvo cuando se pide explícitamente
    // la lista de Estados (ignorarEstado) — ahí Rechazada si debe poder
    // elegirse como filtro explícito, ver nota en ObtenerOpcionesFiltroAsync.
    private IQueryable<Transaccion> ConstruirQueryFiltrado(
        FiltroReporte filtro,
        bool ignorarUsuario = false,
        bool ignorarMarca = false,
        bool ignorarEstado = false,
        bool incluirRechazadaCancelada = false)
    {
        var query = _dbContext.Transacciones
            .Include(t => t.Usuario).ThenInclude(u => u.Proyecto).ThenInclude(p => p.Marca)
            .AsQueryable();

        if (!incluirRechazadaCancelada)
        {
            query = query.Where(t => t.Estado != EstadoTransaccion.Rechazada && t.Estado != EstadoTransaccion.Cancelada);
        }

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

        return query;
    }

    // Opciones en cascada de TODOS los dropdowns de filtro (Marca/Mes/Año/
    // Estatus/Usuario) — 20 dic 2026, corregido el mismo día tras la prueba
    // del usuario. Ninguna de estas 5 listas acota ya por el periodo
    // elegido (Mes/Año) — todas ven el histórico completo de transacciones,
    // acotado solo entre sí (Marca/Estado/Usuario). Esto corrige 2 reportes
    // del usuario: (1) Estatus solo mostraba "Rechazada" porque la query SÍ
    // filtraba por el mes/año actual; (2) Mes/Año necesitan verse completos
    // para poder ofrecer la opción "Todos" en el frontend sin que al
    // elegirla el propio catálogo de meses/años se reduzca a casi nada.
    //
    // Estados: a diferencia de las otras 4 listas, SÍ incluye Rechazada/
    // Cancelada como opción elegible (incluirRechazadaCancelada: true) —
    // el usuario preguntó por qué no aparecían "todos los demás estatus que
    // están escritos en la base de datos", así que el dropdown debe listar
    // el universo completo de los 11 estatus que existan, aunque el reporte
    // de Centros de Costo/Usuarios nunca sume Rechazada/Cancelada salvo que
    // el usuario filtre explícitamente por ese estatus (ConstruirQueryPeriodo
    // ya se encarga de esa regla de negocio, no esta lista de opciones).
    public async Task<OpcionesFiltroReporteResponse> ObtenerOpcionesFiltroAsync(FiltroReporte filtro)
    {
        var estados = await ConstruirQueryFiltrado(filtro, ignorarEstado: true, incluirRechazadaCancelada: true)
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

        // Años: todos los años distintos con transacciones (dado
        // Marca/Estado/Usuario, sin acotar por el propio Año ni por Mes).
        var anios = await ConstruirQueryFiltrado(filtro)
            .Select(t => (t.FechaDeposito ?? t.FechaCreacion).Year)
            .Distinct()
            .ToListAsync();

        // Meses: acotados por el Año ya elegido (si hay uno) — si no hay
        // Año elegido, se listan los meses distintos de TODAS las
        // transacciones sin importar el año.
        var queryMeses = ConstruirQueryFiltrado(filtro);
        if (filtro.Anio.HasValue)
        {
            queryMeses = queryMeses.Where(t => (t.FechaDeposito ?? t.FechaCreacion).Year == filtro.Anio.Value);
        }
        var meses = await queryMeses
            .Select(t => (t.FechaDeposito ?? t.FechaCreacion).Month)
            .Distinct()
            .ToListAsync();

        return new OpcionesFiltroReporteResponse
        {
            Estados = estados
                .OrderBy(e => e)
                .Select(e => new OpcionEstadoReporteResponse { Valor = e })
                .ToList(),
            Usuarios = usuarios
                .OrderBy(u => u.Nombre)
                .Select(u => new OpcionUsuarioReporteResponse { Id = u.UsuarioId, NombreCompleto = u.Nombre })
                .ToList(),
            Marcas = marcas
                .OrderBy(m => m.Nombre)
                .Select(m => new OpcionMarcaReporteResponse { Id = m.MarcaId, Nombre = m.Nombre })
                .ToList(),
            Anios = anios
                .OrderByDescending(a => a)
                .Select(a => new OpcionAnioReporteResponse { Valor = a })
                .ToList(),
            Meses = meses
                .OrderBy(m => m)
                .Select(m => new OpcionMesReporteResponse { Valor = m })
                .ToList()
        };
    }

    public async Task<SankeyEstatusResponse> ObtenerSankeyEstatusAsync(FiltroReporte filtro)
    {
        // El Sankey es un dashboard operativo de TODO el periodo: a
        // diferencia de ConstruirQueryPeriodo, SÍ incluye Rechazada/
        // Cancelada (igual criterio que ObtenerDashboardEstatusAsync), para
        // que las 11 ramas sumen el 100% de lo que realmente pasó.
        var (inicio, fin) = ResolverPeriodo(filtro);

        var query = _dbContext.Transacciones
            .Include(t => t.Usuario).ThenInclude(u => u.Proyecto)
            .Where(t => (t.FechaDeposito ?? t.FechaCreacion) >= inicio && (t.FechaDeposito ?? t.FechaCreacion) < fin);

        if (filtro.MarcaId.HasValue)
        {
            query = query.Where(t => t.Usuario.Proyecto.MarcaId == filtro.MarcaId.Value);
        }

        if (filtro.UsuarioId.HasValue)
        {
            query = query.Where(t => t.UsuarioId == filtro.UsuarioId.Value);
        }

        var transacciones = await query
            .Select(t => new { t.Estado, t.MontoSolicitado })
            .ToListAsync();

        var montoTotal = transacciones.Sum(t => t.MontoSolicitado);

        var ramas = transacciones
            .GroupBy(t => t.Estado)
            .Select(g =>
            {
                var monto = g.Sum(t => t.MontoSolicitado);
                return new SankeyEstatusItem
                {
                    Estado = (int)g.Key,
                    Cantidad = g.Count(),
                    MontoSolicitado = monto,
                    Porcentaje = montoTotal > 0 ? Math.Round(monto / montoTotal * 100, 2) : 0m
                };
            })
            .OrderBy(i => i.Estado)
            .ToList();

        return new SankeyEstatusResponse
        {
            Ramas = ramas,
            MontoTotal = montoTotal,
            TotalTransacciones = transacciones.Count
        };
    }

    public async Task<IReadOnlyList<ResumenCentroCostoResponse>> ObtenerResumenCentrosCostoAsync(FiltroReporte filtro)
    {
        var transacciones = await ConstruirQueryPeriodo(filtro)
            .Where(t => t.Usuario.CentroCostoId != null)
            .Select(t => new
            {
                t.Usuario.CentroCostoId,
                t.MontoSolicitado
            })
            .ToListAsync();

        var gastadoPorCentro = transacciones
            .GroupBy(t => t.CentroCostoId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(t => t.MontoSolicitado));

        // Se listan TODOS los centros de costo activos de la marca (o de
        // todas si no hay filtro), no solo los que tuvieron movimiento en el
        // periodo — así un centro en 0% también aparece, en vez de
        // desaparecer de la tabla.
        var centrosQuery = _dbContext.CentrosCosto
            .Include(c => c.Marca)
            .Where(c => c.Activo);

        if (filtro.MarcaId.HasValue)
        {
            centrosQuery = centrosQuery.Where(c => c.MarcaId == filtro.MarcaId.Value);
        }

        var centros = await centrosQuery.ToListAsync();

        return centros
            .Select(c =>
            {
                var gastado = gastadoPorCentro.TryGetValue(c.Id, out var g) ? g : 0m;
                var porcentaje = c.PresupuestoTotal > 0
                    ? Math.Round(gastado / c.PresupuestoTotal * 100, 2)
                    : 0m;

                return new ResumenCentroCostoResponse
                {
                    CentroCostoId = c.Id,
                    CentroCosto = c.Nombre,
                    MarcaId = c.MarcaId,
                    Marca = c.Marca.Nombre,
                    PresupuestoTotal = c.PresupuestoTotal,
                    Gastado = gastado,
                    Saldo = c.PresupuestoTotal - gastado,
                    PorcentajeUsado = porcentaje
                };
            })
            .OrderBy(r => r.Marca).ThenBy(r => r.CentroCosto)
            .ToList();
    }

    public async Task<IReadOnlyList<ResumenUsuarioResponse>> ObtenerResumenUsuariosAsync(FiltroReporte filtro)
    {
        var transacciones = await ConstruirQueryPeriodo(filtro)
            .Select(t => new
            {
                t.UsuarioId,
                t.MontoSolicitado
            })
            .ToListAsync();

        var gastadoPorUsuario = transacciones
            .GroupBy(t => t.UsuarioId)
            .ToDictionary(g => g.Key, g => g.Sum(t => t.MontoSolicitado));

        // Igual que con Centros de Costo: se listan todos los usuarios
        // activos de la marca (o de todas), no solo los que gastaron en el
        // periodo.
        var usuariosQuery = _dbContext.Usuarios
            .Include(u => u.Proyecto).ThenInclude(p => p.Marca)
            .Where(u => u.Activo);

        if (filtro.MarcaId.HasValue)
        {
            usuariosQuery = usuariosQuery.Where(u => u.Proyecto.MarcaId == filtro.MarcaId.Value);
        }

        var usuarios = await usuariosQuery.ToListAsync();

        return usuarios
            .Select(u =>
            {
                var gastado = gastadoPorUsuario.TryGetValue(u.Id, out var g) ? g : 0m;
                var cuota = u.CuotaIndividual ?? 0m;

                return new ResumenUsuarioResponse
                {
                    UsuarioId = u.Id,
                    Usuario = u.NombreCompleto,
                    MarcaId = u.Proyecto.MarcaId,
                    Marca = u.Proyecto.Marca.Nombre,
                    CuotaIndividual = cuota,
                    Gastado = gastado,
                    Saldo = cuota - gastado
                };
            })
            .OrderBy(r => r.Marca).ThenBy(r => r.Usuario)
            .ToList();
    }

    public async Task<DashboardEstatusResponse> ObtenerDashboardEstatusAsync(FiltroReporte filtro)
    {
        // A diferencia de los otros 2 reportes, aquí SÍ interesa ver
        // Rechazada/Cancelada (es un dashboard operativo de TODO lo que
        // pasó en el periodo, no solo lo que comprometió presupuesto) —
        // por eso no reutiliza ConstruirQueryPeriodo tal cual, solo su
        // mismo cálculo de rango de fechas.
        var (inicio, fin) = ResolverPeriodo(filtro);

        var query = _dbContext.Transacciones
            .Include(t => t.Usuario).ThenInclude(u => u.Proyecto)
            .Where(t => (t.FechaDeposito ?? t.FechaCreacion) >= inicio && (t.FechaDeposito ?? t.FechaCreacion) < fin);

        if (filtro.MarcaId.HasValue)
        {
            query = query.Where(t => t.Usuario.Proyecto.MarcaId == filtro.MarcaId.Value);
        }

        var transacciones = await query
            .Select(t => new { t.Estado, t.MontoSolicitado })
            .ToListAsync();

        var porEstado = transacciones
            .GroupBy(t => t.Estado)
            .Select(g => new DashboardEstatusItem
            {
                Estado = (int)g.Key,
                Cantidad = g.Count(),
                MontoSolicitado = g.Sum(t => t.MontoSolicitado)
            })
            .OrderBy(i => i.Estado)
            .ToList();

        return new DashboardEstatusResponse
        {
            PorEstado = porEstado,
            TotalTransacciones = transacciones.Count
        };
    }

    // ===== Exportación a Excel (.xlsx) — entrega 2, 19 dic 2026 =====
    // Estilo acordado con el usuario: cabecera fondo #404040, texto
    // #FFFFFF, EN MAYÚSCULAS, SIN negrita, centrada horizontal y
    // verticalmente, alto de fila 30, con el AutoFilter de Excel
    // (Ctrl+Shift+L) en la fila de encabezados. Fuente Century Gothic
    // tamaño 11 en TODA la hoja, primera fila inmovilizada (freeze pane).
    // Ajustado 19 dic 2026 tras la primera prueba del usuario.
    private static readonly XLColor ColorCabeceraFondo = XLColor.FromHtml("#404040");
    private static readonly XLColor ColorCabeceraTexto = XLColor.FromHtml("#FFFFFF");
    private const string FuenteHoja = "Century Gothic";
    private const int TamanoFuenteHoja = 11;
    private const double AltoFilaCabecera = 30;

    // Colores de estatus (19 dic 2026): tomados tal cual de
    // transacciones-admin.scss (.chip-estado &.estado-xxx), para que el
    // Excel luzca exactamente igual que la tabla de la pantalla. La llave
    // es el nombre del enum Estado tal como lo da t.Estado.ToString().
    private static readonly Dictionary<string, (string Fondo, string Texto)> ColoresEstatus = new()
    {
        ["Solicitada"] = ("#E3F2FD", "#1565C0"),
        ["Aprobada"] = ("#E8F5E9", "#2E7D32"),
        ["Depositada"] = ("#EDE7F6", "#5E35B1"),
        ["Comprobada"] = ("#E0F2F1", "#00695C"),
        ["Cerrada"] = ("#ECEFF1", "#455A64"),
        ["Rechazada"] = ("#FFEBEE", "#C62828"),
        ["PendienteCatalogoSat"] = ("#FFF8E1", "#F9A825"),
        ["SaldoPendiente"] = ("#FFF3E0", "#EF6C00"),
        ["Descuento"] = ("#FCE4EC", "#AD1457"),
        ["Cancelada"] = ("#F5F5F5", "#757575"),
        ["Reactivar"] = ("#FFF3E0", "#E65100"),
    };

    // "SolicitudDinero" (nombre del enum TipoTransaccion) -> etiqueta
    // legible, acordado 19 dic 2026.
    private static string EtiquetaTipoTransaccion(string tipo) =>
        tipo == "SolicitudDinero" ? "Solicitud de Dinero" : "Reembolso";

    // Crea la hoja, escribe los encabezados ya dados (EN MAYÚSCULAS), aplica
    // la fuente a TODA la hoja (antes de llenar datos, para que la hereden
    // también las celdas de datos), el estilo de cabecera, el AutoFilter,
    // y el alto de la fila de cabecera. Regresa la hoja lista para que el
    // método que llama solo escriba los renglones de datos a partir de la
    // fila 2.
    private static IXLWorksheet CrearHojaConEstilo(XLWorkbook libro, string nombreHoja, string[] encabezados)
    {
        var hoja = libro.Worksheets.Add(nombreHoja);

        hoja.Style.Font.FontName = FuenteHoja;
        hoja.Style.Font.FontSize = TamanoFuenteHoja;

        for (var col = 0; col < encabezados.Length; col++)
        {
            var celda = hoja.Cell(1, col + 1);
            celda.Value = encabezados[col].ToUpperInvariant();
            celda.Style.Fill.BackgroundColor = ColorCabeceraFondo;
            celda.Style.Font.FontColor = ColorCabeceraTexto;
            celda.Style.Font.Bold = false;
            celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            celda.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }

        hoja.Row(1).Height = AltoFilaCabecera;
        hoja.Range(1, 1, 1, encabezados.Length).SetAutoFilter();
        hoja.SheetView.FreezeRows(1);

        return hoja;
    }

    // Escribe la fila de resumen del filtro aplicado, 3 filas después del
    // último registro de datos (acordado 19 dic 2026). filaUltimoDato es la
    // fila del último renglón con datos (o 1, la de encabezados, si no hubo
    // ningún dato).
    private static void EscribirResumenFiltro(IXLWorksheet hoja, int filaUltimoDato, string nombreMarca, FiltroReporte filtro)
    {
        var filaResumen = filaUltimoDato + 1 + 3; // 3 filas de separación
        hoja.Cell(filaResumen, 1).Value = $"Marca: {nombreMarca} | {DescribirPeriodo(filtro)}";
        hoja.Cell(filaResumen, 1).Style.Font.Italic = true;
    }

    private static byte[] GuardarLibro(XLWorkbook libro)
    {
        using var stream = new MemoryStream();
        libro.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<byte[]> ExportarResumenCentrosCostoAsync(FiltroReporte filtro, string nombreMarca)
    {
        var datos = await ObtenerResumenCentrosCostoAsync(filtro);

        using var libro = new XLWorkbook();
        var hoja = CrearHojaConEstilo(libro, "Centros de costo",
            new[] { "Centro de costo", "Marca", "Presupuesto total", "Gastado", "Saldo", "% usado" });

        var fila = 2;
        foreach (var r in datos)
        {
            hoja.Cell(fila, 1).Value = r.CentroCosto;
            hoja.Cell(fila, 2).Value = r.Marca;
            hoja.Cell(fila, 3).Value = r.PresupuestoTotal;
            hoja.Cell(fila, 4).Value = r.Gastado;
            hoja.Cell(fila, 5).Value = r.Saldo;
            hoja.Cell(fila, 6).Value = r.PorcentajeUsado / 100m;
            hoja.Cell(fila, 6).Style.NumberFormat.Format = "0.00%";
            fila++;
        }

        hoja.Columns(3, 5).Style.NumberFormat.Format = "$#,##0.00";
        hoja.Columns().AdjustToContents();
        EscribirResumenFiltro(hoja, fila - 1, nombreMarca, filtro);

        return GuardarLibro(libro);
    }

    public async Task<byte[]> ExportarResumenUsuariosAsync(FiltroReporte filtro, string nombreMarca)
    {
        var datos = await ObtenerResumenUsuariosAsync(filtro);

        using var libro = new XLWorkbook();
        var hoja = CrearHojaConEstilo(libro, "Usuarios",
            new[] { "Usuario", "Marca", "Cuota individual", "Gastado", "Saldo" });

        var fila = 2;
        foreach (var r in datos)
        {
            hoja.Cell(fila, 1).Value = r.Usuario;
            hoja.Cell(fila, 2).Value = r.Marca;
            hoja.Cell(fila, 3).Value = r.CuotaIndividual;
            hoja.Cell(fila, 4).Value = r.Gastado;
            hoja.Cell(fila, 5).Value = r.Saldo;
            fila++;
        }

        hoja.Columns(3, 5).Style.NumberFormat.Format = "$#,##0.00";
        hoja.Columns().AdjustToContents();
        EscribirResumenFiltro(hoja, fila - 1, nombreMarca, filtro);

        return GuardarLibro(libro);
    }

    public async Task<byte[]> ExportarDetalleTransaccionesAsync(FiltroReporte filtro, string nombreMarca)
    {
        // A diferencia de los 2 exports anteriores, el detalle SÍ incluye
        // Rechazada/Cancelada (es un detalle de auditoría del periodo
        // completo) — mismo criterio que ObtenerDashboardEstatusAsync, por
        // eso no reutiliza ConstruirQueryPeriodo tal cual.
        var (inicio, fin) = ResolverPeriodo(filtro);

        var query = _dbContext.Transacciones
            .Include(t => t.Usuario).ThenInclude(u => u.Proyecto).ThenInclude(p => p.Marca)
            .Where(t => (t.FechaDeposito ?? t.FechaCreacion) >= inicio && (t.FechaDeposito ?? t.FechaCreacion) < fin);

        if (filtro.MarcaId.HasValue)
        {
            query = query.Where(t => t.Usuario.Proyecto.MarcaId == filtro.MarcaId.Value);
        }

        var datos = await query
            .OrderBy(t => t.Id)
            .Select(t => new DetalleTransaccionReporteItem
            {
                Folio = t.Id,
                Usuario = t.Usuario.NombreCompleto,
                Marca = t.Usuario.Proyecto.Marca.Nombre,
                Tipo = t.TipoTransaccion.ToString(),
                Estado = t.Estado.ToString(),
                MontoSolicitado = t.MontoSolicitado,
                FechaCreacion = t.FechaCreacion,
                FechaAprobacionCoordinador = t.FechaAprobacionCoordinador,
                FechaAprobacionEjecutivo = t.FechaAprobacionEjecutivo,
                FechaDeposito = t.FechaDeposito,
                FechaComprobacion = t.FechaComprobacion
            })
            .ToListAsync();

        using var libro = new XLWorkbook();
        // Columna 5 renombrada de "Estado" a "Estatus" (acordado 19 dic 2026).
        var hoja = CrearHojaConEstilo(libro, "Transacciones", new[]
        {
            "Folio", "Usuario", "Marca", "Tipo", "Estatus", "Monto solicitado",
            "Fecha creación", "Fecha aprobación Coordinador", "Fecha aprobación Ejecutivo",
            "Fecha depósito", "Fecha comprobación"
        });

        var fila = 2;
        foreach (var r in datos)
        {
            hoja.Cell(fila, 1).Value = r.Folio;
            hoja.Cell(fila, 2).Value = r.Usuario;
            hoja.Cell(fila, 3).Value = r.Marca;
            hoja.Cell(fila, 4).Value = EtiquetaTipoTransaccion(r.Tipo);
            hoja.Cell(fila, 5).Value = r.Estado;

            // Pinta la celda de Estatus exactamente como en
            // transacciones-admin (.chip-estado &.estado-xxx).
            if (ColoresEstatus.TryGetValue(r.Estado, out var colores))
            {
                hoja.Cell(fila, 5).Style.Fill.BackgroundColor = XLColor.FromHtml(colores.Fondo);
                hoja.Cell(fila, 5).Style.Font.FontColor = XLColor.FromHtml(colores.Texto);
            }

            hoja.Cell(fila, 6).Value = r.MontoSolicitado;
            // Formato de fecha acordado 19 dic 2026: yyyy-MM-dd, hora igual.
            hoja.Cell(fila, 7).Value = r.FechaCreacion.DateTime;
            if (r.FechaAprobacionCoordinador.HasValue) hoja.Cell(fila, 8).Value = r.FechaAprobacionCoordinador.Value.DateTime;
            if (r.FechaAprobacionEjecutivo.HasValue) hoja.Cell(fila, 9).Value = r.FechaAprobacionEjecutivo.Value.DateTime;
            if (r.FechaDeposito.HasValue) hoja.Cell(fila, 10).Value = r.FechaDeposito.Value.DateTime;
            if (r.FechaComprobacion.HasValue) hoja.Cell(fila, 11).Value = r.FechaComprobacion.Value.DateTime;
            fila++;
        }

        hoja.Column(6).Style.NumberFormat.Format = "$#,##0.00";
        hoja.Columns(7, 11).Style.DateFormat.Format = "yyyy-MM-dd HH:mm";
        hoja.Columns().AdjustToContents();
        EscribirResumenFiltro(hoja, fila - 1, nombreMarca, filtro);

        return GuardarLibro(libro);
    }
}
