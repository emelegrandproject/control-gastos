// ============================================================
// REEMPLAZA: ControlGastos.Infrastructure/Security/AuthService.cs
// ============================================================
// Cambio de esta entrega (1 dic 2026): se agrega
// .Include(u => u.Proyecto) a la consulta de LoginAsync. Es
// obligatorio porque JwtTokenGenerator.GenerarToken ahora lee
// usuario.Proyecto.MarcaId (antes leía usuario.MarcaId directo); sin
// este Include, Proyecto sería null y tronaría en tiempo de ejecución
// con NullReferenceException al hacer login.
// Sin ningún otro cambio en el archivo.
// ============================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ControlGastos.Application.Abstractions;
using ControlGastos.Application.DTOs;
using ControlGastos.Infrastructure.Persistence;

namespace ControlGastos.Infrastructure.Security;

public class AuthService : IAuthService
{
    private readonly ControlGastosDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly JwtSettings _jwtSettings;

    public AuthService(
        ControlGastosDbContext dbContext,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IOptions<JwtSettings> jwtSettings)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _jwtSettings = jwtSettings.Value;
    }

    public async Task<(LoginResponse? Resultado, string? Error)> LoginAsync(LoginRequest request)
    {
        var usuario = await _dbContext.Usuarios
            .Include(u => u.Rol)
            .Include(u => u.Proyecto)
            .FirstOrDefaultAsync(u => u.CorreoCorporativo == request.CorreoCorporativo);

        if (usuario is null)
        {
            return (null, "Correo o contraseña incorrectos.");
        }

        var passwordValida = _passwordHasher.Verify(request.Password, usuario.PasswordHash);
        if (!passwordValida)
        {
            return (null, "Correo o contraseña incorrectos.");
        }

        if (!usuario.Activo)
        {
            var tieneCodigoPendiente = await _dbContext.CodigosRecuperacionPassword
                .AnyAsync(c => c.UsuarioId == usuario.Id && !c.Usado);

            if (tieneCodigoPendiente)
            {
                return (null, "Usuario inactivo porque solicitó actualización de contraseña. Revisa tu correo para activar tu cuenta de nuevo.");
            }

            return (null, "Tu cuenta está desactivada. Contacta a un administrador.");
        }

        var token = _jwtTokenGenerator.GenerarToken(usuario);

        return (new LoginResponse
        {
            Token = token,
            NombreCompleto = usuario.NombreCompleto,
            CorreoCorporativo = usuario.CorreoCorporativo,
            Rol = usuario.Rol.Nombre,
            ExpiraEn = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiracionMinutos)
        }, null);
    }
}
