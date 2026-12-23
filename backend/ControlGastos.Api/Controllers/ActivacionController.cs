using Microsoft.AspNetCore.Mvc;
using ControlGastos.Application.Abstractions;
using ControlGastos.Application.DTOs;

namespace ControlGastos.Api.Controllers;

[ApiController]
[Route("api/activacion")]
public class ActivacionController : ControllerBase
{
    private readonly IUsuarioService _usuarioService;

    public ActivacionController(IUsuarioService usuarioService)
    {
        _usuarioService = usuarioService;
    }

    [HttpPost("activar-cuenta")]
    public async Task<ActionResult> ActivarCuenta(ActivarCuentaRequest request)
    {
        var (exito, error) = await _usuarioService.ActivarCuentaAsync(request);
        if (!exito)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(new { mensaje = "Cuenta activada correctamente. Ya puedes iniciar sesión." });
    }
}