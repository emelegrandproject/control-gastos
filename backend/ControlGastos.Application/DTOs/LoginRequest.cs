namespace ControlGastos.Application.DTOs;

public class LoginRequest
{
    public string CorreoCorporativo { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}