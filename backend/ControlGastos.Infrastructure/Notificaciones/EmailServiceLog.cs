// ============================================================
// ARCHIVO NUEVO — crear en:
// ControlGastos.Infrastructure/Notificaciones/EmailServiceLog.cs
// (crea la carpeta "Notificaciones", hermana de "Transacciones" y "Catalogos")
// ============================================================
//
// Implementación "stub" de IEmailService: NO envía correo real todavía
// (no hay configuración SMTP). Solo registra en el log qué se habría
// enviado, para no bloquear funcionalidad que ya depende de notificar
// (ver TransaccionService.CancelarAsync). Cuando se configure SMTP real
// al final del proyecto, se agrega una clase nueva (ej. EmailServiceSmtp)
// que implemente IEmailService de verdad, y se cambia UNA línea en
// Program.cs (el AddScoped/AddTransient de IEmailService) — no hace
// falta tocar TransaccionService ni ningún otro consumidor.

using Microsoft.Extensions.Logging;
using ControlGastos.Application.Abstractions;

namespace ControlGastos.Infrastructure.Notificaciones;

public class EmailServiceLog : IEmailService
{
    private readonly ILogger<EmailServiceLog> _logger;

    public EmailServiceLog(ILogger<EmailServiceLog> logger)
    {
        _logger = logger;
    }

    public Task EnviarAsync(string destinatario, string asunto, string cuerpo)
    {
        _logger.LogInformation(
            "[EMAIL PENDIENTE DE SMTP] Para: {Destinatario} | Asunto: {Asunto} | Cuerpo: {Cuerpo}",
            destinatario, asunto, cuerpo);

        return Task.CompletedTask;
    }
}
