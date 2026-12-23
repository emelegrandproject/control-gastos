// ============================================================
// REEMPLAZA: ControlGastos.Api/Controllers/CatalogosController.cs
// ============================================================
// Único cambio de esta entrega (15 dic 2026): se agrega el endpoint
// DELETE catalogo-gasto-trabajador/{id}, justo después de
// ActualizarCatalogoGastoTrabajador. Nada más del archivo se modificó.
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ControlGastos.Application.Abstractions;
using ControlGastos.Application.DTOs;

namespace ControlGastos.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CatalogosController : ControllerBase
{
    private readonly ICatalogoService _catalogoService;
    private readonly IWebHostEnvironment _entorno;

    public CatalogosController(ICatalogoService catalogoService, IWebHostEnvironment entorno)
    {
        _catalogoService = catalogoService;
        _entorno = entorno;
    }

    // ===== Dropdowns (cualquier usuario autenticado) =====

    [HttpGet("companias")]
    public async Task<ActionResult<IReadOnlyList<CompaniaResponse>>> Companias()
    {
        return Ok(await _catalogoService.ListarCompaniasAsync());
    }

    [HttpGet("roles")]
    public async Task<ActionResult<IReadOnlyList<RolResponse>>> Roles()
    {
        return Ok(await _catalogoService.ListarRolesAsync());
    }

    [HttpGet("marcas")]
    public async Task<ActionResult<IReadOnlyList<MarcaResponse>>> Marcas([FromQuery] int? companiaId)
    {
        return Ok(await _catalogoService.ListarMarcasAsync(companiaId));
    }

    [HttpGet("proyectos")]
    public async Task<ActionResult<IReadOnlyList<ProyectoResponse>>> Proyectos([FromQuery] int? marcaId)
    {
        return Ok(await _catalogoService.ListarProyectosAsync(marcaId));
    }

    [HttpGet("bancos")]
    public async Task<ActionResult<IReadOnlyList<BancoResponse>>> Bancos()
    {
        return Ok(await _catalogoService.ListarBancosAsync());
    }

    [HttpGet("tipos-de-gasto")]
    public async Task<ActionResult<IReadOnlyList<TipoDeGastoResponse>>> TiposDeGasto()
    {
        return Ok(await _catalogoService.ListarTiposDeGastoAsync());
    }

    // ===== Administración de Compañías =====

    [HttpGet("companias/admin")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<IReadOnlyList<CompaniaResponse>>> CompaniasAdmin()
    {
        return Ok(await _catalogoService.ListarCompaniasAdminAsync());
    }

    [HttpPost("companias")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<CompaniaResponse>> CrearCompania(CrearCompaniaRequest request)
    {
        var (compania, error) = await _catalogoService.CrearCompaniaAsync(request);
        if (compania is null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(compania);
    }

    [HttpPut("companias/{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<CompaniaResponse>> ActualizarCompania(int id, ActualizarCompaniaRequest request)
    {
        var (compania, error) = await _catalogoService.ActualizarCompaniaAsync(id, request);
        if (compania is null)
        {
            return error == "Compañía no encontrada."
                ? NotFound(new { mensaje = error })
                : BadRequest(new { mensaje = error });
        }
        return Ok(compania);
    }

    [HttpPatch("companias/{id:int}/activar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> ActivarCompania(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoCompaniaAsync(id, true);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    [HttpPatch("companias/{id:int}/desactivar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> DesactivarCompania(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoCompaniaAsync(id, false);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    [HttpPatch("companias/{id:int}/logo")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<CompaniaResponse>> AsignarLogoCompania(int id, AsignarLogoCompaniaRequest request)
    {
        var (compania, logoUrlAnterior, error) = await _catalogoService.AsignarLogoCompaniaAsync(id, request);
        if (compania is null)
        {
            return NotFound(new { mensaje = error });
        }

        EliminarArchivoLogoSiExiste(logoUrlAnterior, "companias");

        return Ok(compania);
    }

    // ===== Administración de Marcas =====

    [HttpGet("marcas/admin")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<IReadOnlyList<MarcaResponse>>> MarcasAdmin([FromQuery] int? companiaId)
    {
        return Ok(await _catalogoService.ListarMarcasAdminAsync(companiaId));
    }

    [HttpPost("marcas")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<MarcaResponse>> CrearMarca(CrearMarcaRequest request)
    {
        var (marca, error) = await _catalogoService.CrearMarcaAsync(request);
        if (marca is null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(marca);
    }

    [HttpPut("marcas/{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<MarcaResponse>> ActualizarMarca(int id, ActualizarMarcaRequest request)
    {
        var (marca, error) = await _catalogoService.ActualizarMarcaAsync(id, request);
        if (marca is null)
        {
            return error == "Marca no encontrada."
                ? NotFound(new { mensaje = error })
                : BadRequest(new { mensaje = error });
        }
        return Ok(marca);
    }

    [HttpPatch("marcas/{id:int}/activar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> ActivarMarca(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoMarcaAsync(id, true);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    [HttpPatch("marcas/{id:int}/desactivar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> DesactivarMarca(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoMarcaAsync(id, false);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    [HttpPatch("marcas/{id:int}/logo")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<MarcaResponse>> AsignarLogoMarca(int id, AsignarLogoMarcaRequest request)
    {
        var (marca, logoUrlAnterior, error) = await _catalogoService.AsignarLogoMarcaAsync(id, request);
        if (marca is null)
        {
            return NotFound(new { mensaje = error });
        }

        EliminarArchivoLogoSiExiste(logoUrlAnterior, "marcas");

        return Ok(marca);
    }

    // ===== Administración de Proyectos =====

    [HttpGet("proyectos/admin")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<IReadOnlyList<ProyectoResponse>>> ProyectosAdmin([FromQuery] int? marcaId)
    {
        return Ok(await _catalogoService.ListarProyectosAdminAsync(marcaId));
    }

    [HttpPost("proyectos")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<ProyectoResponse>> CrearProyecto(CrearProyectoRequest request)
    {
        var (proyecto, error) = await _catalogoService.CrearProyectoAsync(request);
        if (proyecto is null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(proyecto);
    }

    [HttpPut("proyectos/{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<ProyectoResponse>> ActualizarProyecto(int id, ActualizarProyectoRequest request)
    {
        var (proyecto, error) = await _catalogoService.ActualizarProyectoAsync(id, request);
        if (proyecto is null)
        {
            return error == "Proyecto no encontrado."
                ? NotFound(new { mensaje = error })
                : BadRequest(new { mensaje = error });
        }
        return Ok(proyecto);
    }

    [HttpPatch("proyectos/{id:int}/activar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> ActivarProyecto(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoProyectoAsync(id, true);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    [HttpPatch("proyectos/{id:int}/desactivar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> DesactivarProyecto(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoProyectoAsync(id, false);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    // ===== Administración de Roles =====

    [HttpGet("roles/admin")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<IReadOnlyList<RolResponse>>> RolesAdmin()
    {
        return Ok(await _catalogoService.ListarRolesAdminAsync());
    }

    [HttpPost("roles")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<RolResponse>> CrearRol(CrearRolRequest request)
    {
        var (rol, error) = await _catalogoService.CrearRolAsync(request);
        if (rol is null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(rol);
    }

    [HttpPut("roles/{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<RolResponse>> ActualizarRol(int id, ActualizarRolRequest request)
    {
        var (rol, error) = await _catalogoService.ActualizarRolAsync(id, request);
        if (rol is null)
        {
            return error == "Rol no encontrado."
                ? NotFound(new { mensaje = error })
                : BadRequest(new { mensaje = error });
        }
        return Ok(rol);
    }

    [HttpPatch("roles/{id:int}/activar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> ActivarRol(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoRolAsync(id, true);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    [HttpPatch("roles/{id:int}/desactivar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> DesactivarRol(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoRolAsync(id, false);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    // ===== Administración de Bancos =====

    [HttpGet("bancos/admin")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<IReadOnlyList<BancoResponse>>> BancosAdmin()
    {
        return Ok(await _catalogoService.ListarBancosAdminAsync());
    }

    [HttpPost("bancos")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<BancoResponse>> CrearBanco(CrearBancoRequest request)
    {
        var (banco, error) = await _catalogoService.CrearBancoAsync(request);
        if (banco is null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(banco);
    }

    [HttpPut("bancos/{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<BancoResponse>> ActualizarBanco(int id, ActualizarBancoRequest request)
    {
        var (banco, error) = await _catalogoService.ActualizarBancoAsync(id, request);
        if (banco is null)
        {
            return error == "Banco no encontrado."
                ? NotFound(new { mensaje = error })
                : BadRequest(new { mensaje = error });
        }
        return Ok(banco);
    }

    [HttpPatch("bancos/{id:int}/activar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> ActivarBanco(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoBancoAsync(id, true);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    [HttpPatch("bancos/{id:int}/desactivar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> DesactivarBanco(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoBancoAsync(id, false);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    [HttpPatch("bancos/{id:int}/logo")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<BancoResponse>> AsignarLogoBanco(int id, AsignarLogoBancoRequest request)
    {
        var (banco, logoUrlAnterior, error) = await _catalogoService.AsignarLogoBancoAsync(id, request);
        if (banco is null)
        {
            return NotFound(new { mensaje = error });
        }

        EliminarArchivoLogoSiExiste(logoUrlAnterior, "bancos");

        return Ok(banco);
    }

    /// <summary>
    /// Borra el archivo físico del logo anterior en wwwroot/uploads/{carpeta},
    /// solo si la URL es distinta a la nueva y apunta a esa carpeta (evita
    /// borrar algo fuera de control si en el futuro se guardan URLs externas).
    /// Cualquier error al borrar se ignora silenciosamente: no debe tumbar
    /// la respuesta exitosa de haber asignado el logo nuevo.
    /// </summary>
    private void EliminarArchivoLogoSiExiste(string? logoUrlAnterior, string carpeta)
    {
        if (string.IsNullOrWhiteSpace(logoUrlAnterior))
        {
            return;
        }

        if (!logoUrlAnterior.StartsWith($"/uploads/{carpeta}/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            var nombreArchivo = Path.GetFileName(logoUrlAnterior);
            var carpetaFisica = Path.Combine(_entorno.WebRootPath ?? "wwwroot", "uploads", carpeta);
            var rutaFisica = Path.Combine(carpetaFisica, nombreArchivo);

            if (System.IO.File.Exists(rutaFisica))
            {
                System.IO.File.Delete(rutaFisica);
            }
        }
        catch
        {
            // No interrumpe la operación si el borrado falla (permisos, archivo en uso, etc.).
        }
    }

    // ===== Administración de Tipos de gasto =====

    [HttpGet("tipos-de-gasto/admin")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<IReadOnlyList<TipoDeGastoResponse>>> TiposDeGastoAdmin()
    {
        return Ok(await _catalogoService.ListarTiposDeGastoAdminAsync());
    }

    [HttpPost("tipos-de-gasto")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<TipoDeGastoResponse>> CrearTipoDeGasto(CrearTipoDeGastoRequest request)
    {
        var (tipoDeGasto, error) = await _catalogoService.CrearTipoDeGastoAsync(request);
        if (tipoDeGasto is null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(tipoDeGasto);
    }

    [HttpPut("tipos-de-gasto/{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<TipoDeGastoResponse>> ActualizarTipoDeGasto(int id, ActualizarTipoDeGastoRequest request)
    {
        var (tipoDeGasto, error) = await _catalogoService.ActualizarTipoDeGastoAsync(id, request);
        if (tipoDeGasto is null)
        {
            return error == "Tipo de gasto no encontrado."
                ? NotFound(new { mensaje = error })
                : BadRequest(new { mensaje = error });
        }
        return Ok(tipoDeGasto);
    }

    [HttpPatch("tipos-de-gasto/{id:int}/activar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> ActivarTipoDeGasto(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoTipoDeGastoAsync(id, true);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    [HttpPatch("tipos-de-gasto/{id:int}/desactivar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> DesactivarTipoDeGasto(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoTipoDeGastoAsync(id, false);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    // ===== Administración de Catálogo de productos SAT =====

    [HttpGet("catalogo-productos-sat/admin")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<IReadOnlyList<CatalogoProductoSATResponse>>> CatalogoProductosSATAdmin([FromQuery] int? tipoDeGastoId)
    {
        return Ok(await _catalogoService.ListarCatalogoProductosSATAdminAsync(tipoDeGastoId));
    }

    [HttpPost("catalogo-productos-sat")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<CatalogoProductoSATResponse>> CrearCatalogoProductoSAT(CrearCatalogoProductoSATRequest request)
    {
        var (producto, error) = await _catalogoService.CrearCatalogoProductoSATAsync(request);
        if (producto is null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(producto);
    }

    [HttpPut("catalogo-productos-sat/{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<CatalogoProductoSATResponse>> ActualizarCatalogoProductoSAT(int id, ActualizarCatalogoProductoSATRequest request)
    {
        var (producto, error) = await _catalogoService.ActualizarCatalogoProductoSATAsync(id, request);
        if (producto is null)
        {
            return error == "Registro no encontrado."
                ? NotFound(new { mensaje = error })
                : BadRequest(new { mensaje = error });
        }
        return Ok(producto);
    }

    [HttpPatch("catalogo-productos-sat/{id:int}/activar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> ActivarCatalogoProductoSAT(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoCatalogoProductoSATAsync(id, true);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    [HttpPatch("catalogo-productos-sat/{id:int}/desactivar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> DesactivarCatalogoProductoSAT(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoCatalogoProductoSATAsync(id, false);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    // ===== Administración de Catálogo de gasto por trabajador =====

    [HttpGet("catalogo-gasto-trabajador")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<IReadOnlyList<CatalogoGastoTrabajadorResponse>>> CatalogoGastoTrabajador()
    {
        return Ok(await _catalogoService.ListarCatalogoGastoTrabajadorAsync());
    }

    [HttpPost("catalogo-gasto-trabajador")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<CatalogoGastoTrabajadorResponse>> CrearCatalogoGastoTrabajador(CrearCatalogoGastoTrabajadorRequest request)
    {
        var (registro, error) = await _catalogoService.CrearCatalogoGastoTrabajadorAsync(request);
        if (registro is null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(registro);
    }

    [HttpPut("catalogo-gasto-trabajador/{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<CatalogoGastoTrabajadorResponse>> ActualizarCatalogoGastoTrabajador(int id, ActualizarCatalogoGastoTrabajadorRequest request)
    {
        var (registro, error) = await _catalogoService.ActualizarCatalogoGastoTrabajadorAsync(id, request);
        if (registro is null)
        {
            return error == "Registro no encontrado."
                ? NotFound(new { mensaje = error })
                : BadRequest(new { mensaje = error });
        }
        return Ok(registro);
    }

    [HttpDelete("catalogo-gasto-trabajador/{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> EliminarCatalogoGastoTrabajador(int id)
    {
        var (exito, error) = await _catalogoService.EliminarCatalogoGastoTrabajadorAsync(id);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

// ===== Dropdown de Centros de Costo (cualquier usuario autenticado) =====

    [HttpGet("centros-costo")]
    public async Task<ActionResult<IReadOnlyList<CentroCostoResponse>>> CentrosCosto([FromQuery] int? marcaId)
    {
        return Ok(await _catalogoService.ListarCentrosCostoAsync(marcaId));
    }

    // ===== Administración de Centros de Costo =====

    [HttpGet("centros-costo/admin")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<IReadOnlyList<CentroCostoResponse>>> CentrosCostoAdmin([FromQuery] int? marcaId)
    {
        return Ok(await _catalogoService.ListarCentrosCostoAdminAsync(marcaId));
    }

    [HttpPost("centros-costo")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<CentroCostoResponse>> CrearCentroCosto(CrearCentroCostoRequest request)
    {
        var (centroCosto, error) = await _catalogoService.CrearCentroCostoAsync(request);
        if (centroCosto is null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(centroCosto);
    }

    [HttpPut("centros-costo/{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<CentroCostoResponse>> ActualizarCentroCosto(int id, ActualizarCentroCostoRequest request)
    {
        var (centroCosto, error) = await _catalogoService.ActualizarCentroCostoAsync(id, request);
        if (centroCosto is null)
        {
            return error == "Centro de costo no encontrado."
                ? NotFound(new { mensaje = error })
                : BadRequest(new { mensaje = error });
        }
        return Ok(centroCosto);
    }

    [HttpPatch("centros-costo/{id:int}/activar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> ActivarCentroCosto(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoCentroCostoAsync(id, true);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }

    [HttpPatch("centros-costo/{id:int}/desactivar")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> DesactivarCentroCosto(int id)
    {
        var (exito, error) = await _catalogoService.CambiarEstadoCentroCostoAsync(id, false);
        if (!exito)
        {
            return BadRequest(new { mensaje = error });
        }
        return NoContent();
    }

    // ===== Administración de Aprobador por Marca =====
    //
    // Nuevo (10 dic 2026): antes esta asignación se hacía manual por SQL
    // directo. Solo el Administrador puede ver/crear/eliminar.

    [HttpGet("aprobador-marcas/admin")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<IReadOnlyList<AprobadorMarcaResponse>>> AprobadorMarcasAdmin([FromQuery] int? marcaId)
    {
        return Ok(await _catalogoService.ListarAprobadorMarcasAsync(marcaId));
    }

    [HttpGet("usuarios-aprobadores")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<IReadOnlyList<UsuarioAprobadorCatalogo>>> UsuariosAprobadores()
    {
        return Ok(await _catalogoService.ListarUsuariosAprobadoresAsync());
    }

    [HttpPost("aprobador-marcas")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult<IReadOnlyList<AprobadorMarcaResponse>>> CrearAprobadorMarca(CrearAprobadorMarcaRequest request)
    {
        var (creados, error) = await _catalogoService.CrearAprobadorMarcaAsync(request);
        if (error is not null)
        {
            return BadRequest(new { mensaje = error });
        }
        return Ok(creados);
    }

    [HttpDelete("aprobador-marcas/{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<ActionResult> EliminarAprobadorMarca(int id)
    {
        var (exito, error) = await _catalogoService.EliminarAprobadorMarcaAsync(id);
        if (!exito)
        {
            return NotFound(new { mensaje = error });
        }
        return NoContent();
    }
}
