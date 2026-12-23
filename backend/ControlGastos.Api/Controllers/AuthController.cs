using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ControlGastos.Application.Abstractions;
using ControlGastos.Application.DTOs;

namespace ControlGastos.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IUsuarioService _usuarioService;

    public AuthController(IAuthService authService, IUsuarioService usuarioService)
    {
        _authService = authService;
        _usuarioService = usuarioService;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var (resultado, error) = await _authService.LoginAsync(request);

        if (resultado is null)
        {
            return Unauthorized(new { mensaje = error });
        }

        return Ok(resultado);
    }

    [HttpPost("olvide-contrasena")]
    public async Task<ActionResult> OlvideContrasena(OlvideContrasenaRequest request)
    {
        var (exito, error) = await _usuarioService.IniciarReseteoPorCorreoAsync(request.CorreoCorporativo);
        if (!exito)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(new { mensaje = "Si el correo existe en el sistema, se envió un código de recuperación." });
    }

    [HttpGet("existe-correo")]
    public async Task<ActionResult> ExisteCorreo([FromQuery] string correo)
    {
        var existe = await _usuarioService.ExisteCorreoAsync(correo);
        return Ok(new { existe });
    }

    [HttpPost("activar-cuenta")]
    public async Task<ActionResult> ActivarCuenta(ActivarCuentaRequest request)
    {
        var (exito, error) = await _usuarioService.ActivarCuentaAsync(request);
        if (!exito)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(new { mensaje = "Contraseña actualizada. Ya puedes iniciar sesión." });
    }

    [HttpGet("me")]
    [Authorize]
    public ActionResult Me()
    {
        var id = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var correo = User.FindFirstValue(JwtRegisteredClaimNames.Email);
        var nombre = User.FindFirstValue("nombre");
        var rol = User.FindFirstValue(ClaimTypes.Role);
        var marcaId = User.FindFirstValue("marcaId");

        return Ok(new { id, correo, nombre, rol, marcaId });
    }

    [HttpGet("solo-admin")]
    [Authorize(Roles = "Administrador")]
    public ActionResult SoloAdmin()
    {
        return Ok(new { mensaje = "Si ves esto, tu token tiene el rol Administrador." });
    }
}