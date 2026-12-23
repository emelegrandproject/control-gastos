using ControlGastos.Application.DTOs;

namespace ControlGastos.Application.Abstractions;

public interface IAuthService
{
    Task<(LoginResponse? Resultado, string? Error)> LoginAsync(LoginRequest request);
}