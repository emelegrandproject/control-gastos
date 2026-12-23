// ============================================================
// ARCHIVO NUEVO — crear en:
// ControlGastos.Application/Abstractions/IEmailService.cs
// (misma carpeta donde ya está ITransaccionService.cs)
// ============================================================
//
// Abstracción mínima para envío de correo. La configuración SMTP real
// (servidor, puerto, credenciales) queda pendiente para el final del
// proyecto — mientras tanto se registra una implementación "stub"
// (EmailServiceLog, en Infrastructure) que solo deja constancia en el
// log, para no bloquear features que ya necesitan notificar (como
// CancelarAsync). El día que haya SMTP real, solo se crea una nueva
// implementación (ej. EmailServiceSmtp) y se cambia el registro en
// Program.cs — nada en TransaccionService cambia.

namespace ControlGastos.Application.Abstractions;

public interface IEmailService
{
    Task EnviarAsync(string destinatario, string asunto, string cuerpo);
}
