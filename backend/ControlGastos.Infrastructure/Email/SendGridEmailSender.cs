using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;
using ControlGastos.Application.Abstractions;

namespace ControlGastos.Infrastructure.Email;

public class SendGridEmailSender : IEmailSender
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SendGridEmailSender> _logger;

    public SendGridEmailSender(IConfiguration configuration, ILogger<SendGridEmailSender> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task EnviarCorreoReseteoAsync(string destinatarioCorreo, string codigo)
    {
        var apiKey = _configuration["SendGrid:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogWarning(
                "SendGrid no está configurado todavía; no se envió el correo a {Correo}. Código generado: {Codigo}",
                destinatarioCorreo, codigo);
            return;
        }

        var remitenteCorreo = _configuration["SendGrid:RemitenteCorreo"] ?? "noreply@legrandgastos.com";
        var remitenteNombre = _configuration["SendGrid:RemitenteNombre"] ?? "Gastos LeGrand";
        var urlActivacion = _configuration["Activacion:UrlBase"] ?? string.Empty;

        var cliente = new SendGridClient(apiKey);
        var remitente = new EmailAddress(remitenteCorreo, remitenteNombre);
        var destinatario = new EmailAddress(destinatarioCorreo);

        var cuerpoHtml = $@"
<div style=""font-family: Arial, sans-serif; max-width: 480px; margin: 0 auto; padding: 24px;"">
  <div style=""background-color:#F57C00; color:#ffffff; border-radius:8px; padding:16px; margin-bottom:20px; font-size:14px;"">
    Le notificamos que su cuenta para acceso al portal Gastos LeGrand ha sido restaurada.
  </div>
  <p style=""font-size:14px; color:#333;"">
    Los datos para activar de nuevo su cuenta son los siguientes:
  </p>
  <p style=""font-size:14px; color:#333;"">
    <strong>Usuario:</strong> {destinatarioCorreo}<br>
    <strong>Código:</strong> {codigo}
  </p>
  <p style=""font-size:14px; color:#333;"">
    ¡Ingrese a la siguiente ruta! para generar nuevamente su contraseña de acceso.<br>
    <a href=""{urlActivacion}"" style=""color:#F57C00;"">{urlActivacion}</a>
  </p>
</div>";

        var textoPlano =
            "Los datos para activar de nuevo su cuenta son los siguientes:\n" +
            $"Usuario: {destinatarioCorreo}\n" +
            $"Código: {codigo}\n\n" +
            $"Ingrese a la siguiente ruta para generar nuevamente su contraseña de acceso: {urlActivacion}";

        var mensaje = MailHelper.CreateSingleEmail(
            remitente,
            destinatario,
            "Restauración de cuenta Gastos LeGrand",
            textoPlano,
            cuerpoHtml);

        var respuesta = await cliente.SendEmailAsync(mensaje);
        if (!respuesta.IsSuccessStatusCode)
        {
            var cuerpoError = await respuesta.Body.ReadAsStringAsync();
            _logger.LogError(
                "Error al enviar correo con SendGrid ({StatusCode}): {Cuerpo}",
                respuesta.StatusCode, cuerpoError);
        }
    }
}