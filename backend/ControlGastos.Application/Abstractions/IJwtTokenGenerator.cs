using ControlGastos.Domain.Entities;

namespace ControlGastos.Application.Abstractions;

public interface IJwtTokenGenerator
{
    string GenerarToken(Usuario usuario);
}