// ============================================================
// ARCHIVO NUEVO — crear en:
// ControlGastos.Infrastructure/Transacciones/DescuentosMensualesJob.cs
// (misma carpeta donde ya está TransaccionService.cs)
// ============================================================

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ControlGastos.Application.Abstractions;
using ControlGastos.Domain.Common;

namespace ControlGastos.Infrastructure.Transacciones;

// BackgroundService nativo de .NET (sin dependencias externas, tal como
// se acordó el 20 nov 2026). Revisa una vez al día si ya es el día 4 (o
// después) del mes y, si no ha corrido todavía este mes, ejecuta
// AplicarDescuentosAsync — el mismo proceso que el endpoint manual del
// Administrador (POST /transacciones/jobs/aplicar-descuentos).
//
// Es idempotente por diseño: AplicarDescuentosAsync solo toma
// transacciones que SIGUEN en SaldoPendiente, así que si el servicio se
// reinicia varias veces el mismo día 4 (o corre manualmente justo antes),
// no se duplica nada — una transacción ya marcada como Descuento no
// vuelve a aparecer en el query hasta que el Administrador la reactive.
public class DescuentosMensualesJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DescuentosMensualesJob> _logger;

    // Día del mes en que debe aplicarse el descuento (acordado 20 nov 2026:
    // "al cuarto día deben aparecer marcadas").
    private const int DiaDelMesParaAplicar = 4;

    private int? _ultimoAnioEjecutado;
    private int? _ultimoMesEjecutado;

    public DescuentosMensualesJob(IServiceScopeFactory scopeFactory, ILogger<DescuentosMensualesJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var ahora = FechaMexico.Ahora();

                var yaEjecutadoEsteMes = _ultimoAnioEjecutado == ahora.Year && _ultimoMesEjecutado == ahora.Month;

                if (ahora.Day >= DiaDelMesParaAplicar && !yaEjecutadoEsteMes)
                {
                    using var scope = _scopeFactory.CreateScope();
                    var transaccionService = scope.ServiceProvider.GetRequiredService<ITransaccionService>();

                    var resultado = await transaccionService.AplicarDescuentosAsync();

                    _ultimoAnioEjecutado = ahora.Year;
                    _ultimoMesEjecutado = ahora.Month;

                    _logger.LogInformation(
                        "Job de descuentos mensuales ejecutado: {Cantidad} transacción(es) marcada(s) como Descuento. IDs: {Ids}",
                        resultado.TransaccionesMarcadas,
                        string.Join(", ", resultado.TransaccionesIds));
                }
            }
            catch (Exception ex)
            {
                // No se detiene el servicio por un error puntual (ej. BD caída
                // momentáneamente); se reintenta en el próximo ciclo. Si el
                // job sigue fallando, queda el disparo manual del
                // Administrador como respaldo (acordado 18 nov 2026).
                _logger.LogError(ex, "Falló la ejecución del job de descuentos mensuales; se reintentará en el próximo ciclo.");
            }

            // Revisa una vez al día; de sobra para no perder el día 4,
            // incluso si el proceso se reinicia varias veces en el mismo día.
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }
}
