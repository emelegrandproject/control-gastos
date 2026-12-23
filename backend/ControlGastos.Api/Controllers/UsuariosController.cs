using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ControlGastos.Application.Abstractions;
using ControlGastos.Application.DTOs;

namespace ControlGastos.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrador")]
public class UsuariosController : ControllerBase
{
		private readonly IUsuarioService _usuarioService;
	
		public UsuariosController(IUsuarioService usuarioService)
		{
			_usuarioService = usuarioService;
		}
	
		[HttpGet]
		public async Task<ActionResult<IReadOnlyList<UsuarioResponse>>> Listar()
		{
			return Ok(await _usuarioService.ListarAsync());
		}
	
		[HttpGet("{id:int}")]
		public async Task<ActionResult<UsuarioResponse>> ObtenerPorId(int id)
		{
			var usuario = await _usuarioService.ObtenerPorIdAsync(id);
			if (usuario is null)
			{
				return NotFound(new { mensaje = "Usuario no encontrado." });
			}
			return Ok(usuario);
		}

		[HttpGet("{id:int}/detalle")]
		public async Task<ActionResult<UsuarioDetalleResponse>> ObtenerDetalle(int id)
		{
			var usuario = await _usuarioService.ObtenerDetalleAsync(id);
			if (usuario is null)
			{
				return NotFound(new { mensaje = "Usuario no encontrado." });
			}
			return Ok(usuario);
		}
	
		[HttpPost]
		public async Task<ActionResult<UsuarioResponse>> Crear(CrearUsuarioRequest request)
		{
			var (usuario, error) = await _usuarioService.CrearAsync(request);
			if (error is not null)
			{
				return BadRequest(new { mensaje = error });
			}
	
			return CreatedAtAction(nameof(ObtenerPorId), new { id = usuario!.Id }, usuario);
		}
		
		[HttpPut("{id:int}")]
		public async Task<ActionResult<UsuarioResponse>> Actualizar(int id, ActualizarUsuarioRequest request)
		{
			var (usuario, error) = await _usuarioService.ActualizarAsync(id, request);
			if (error is not null)
			{
				return error == "Usuario no encontrado."
					? NotFound(new { mensaje = error })
					: BadRequest(new { mensaje = error });
			}
			return Ok(usuario);
		}
		
		[HttpPatch("{id:int}/desactivar")]
		public async Task<ActionResult> Desactivar(int id)
		{
			var (exito, error) = await _usuarioService.CambiarEstadoAsync(id, false);
			if (!exito)
			{
				return NotFound(new { mensaje = error });
			}
			return NoContent();
		}
		
		[HttpPatch("{id:int}/activar")]
		public async Task<ActionResult> Activar(int id)
		{
			var (exito, error) = await _usuarioService.CambiarEstadoAsync(id, true);
			if (!exito)
			{
				return NotFound(new { mensaje = error });
			}
			return NoContent();
		}
		
		[HttpPost("{id:int}/resetear-contrasena")]
		public async Task<ActionResult> ResetearContrasena(int id)
		{
			var (exito, error) = await _usuarioService.IniciarReseteoAsync(id);
			if (!exito)
			{
				return NotFound(new { mensaje = error });
			}
			return Ok(new { mensaje = "Se generó el código y se envió el correo de restauración. La cuenta queda desactivada hasta que el usuario la active." });
		}
	
		[HttpPut("{id:int}/contrasena")]
		public async Task<ActionResult> ResetearContrasenaManual(int id, ResetearContrasenaManualRequest request)
		{
			var (exito, error) = await _usuarioService.ResetearContrasenaManualAsync(id, request.NuevaContrasena);
			if (!exito)
			{
				return NotFound(new { mensaje = error });
			}
			return Ok(new { mensaje = "Contraseña actualizada manualmente." });
		}
}