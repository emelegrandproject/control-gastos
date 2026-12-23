// ============================================================
// REEMPLAZA: ControlGastos.Infrastructure/Security/JwtTokenGenerator.cs
// ============================================================
// Cambio de esta entrega (1 dic 2026): usuario.MarcaId ya no existe
// (se eliminó por redundante con ProyectoId). Se cambia a
// usuario.Proyecto.MarcaId.
//
// IMPORTANTE: esto requiere que quien llame a GenerarToken(usuario) haya
// cargado la navegación Proyecto con .Include(u => u.Proyecto). Ya se
// verificó y se corrigió AuthService.cs (el único caller) en esta misma
// entrega — ver AuthService.cs más abajo.
// ============================================================

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ControlGastos.Application.Abstractions;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Security;

public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtSettings _settings;

    public JwtTokenGenerator(IOptions<JwtSettings> settings)
    {
        _settings = settings.Value;
    }

    public string GenerarToken(Usuario usuario)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.CorreoCorporativo),
            new("nombre", usuario.NombreCompleto),
            new(ClaimTypes.Role, usuario.Rol.Nombre),
            new("marcaId", usuario.Proyecto.MarcaId.ToString())
        };

        var llave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SecretKey));
        var credenciales = new SigningCredentials(llave, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_settings.ExpiracionMinutos),
            signingCredentials: credenciales
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
