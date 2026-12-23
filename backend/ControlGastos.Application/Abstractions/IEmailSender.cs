namespace ControlGastos.Application.Abstractions;

public interface IEmailSender
{
    Task EnviarCorreoReseteoAsync(string destinatarioCorreo, string codigo);
}