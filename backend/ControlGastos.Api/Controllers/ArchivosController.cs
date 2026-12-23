// ============================================================
// REEMPLAZA: ControlGastos.Api/Controllers/ArchivosController.cs
// ============================================================
// Agregado (2 dic 2026): endpoint "comprobantes-transaccion".
//
// El frontend (transaccion-comprobante-dialog.ts, transacciones.ts)
// ya llamaba a POST /archivos/comprobantes-transaccion desde que se
// construyó el módulo de comprobación, pero el endpoint nunca se
// había creado en este controlador — solo existían los 3 de logos
// (logos-banco, logos-compania, logos-marca). Por eso "Agregar
// comprobante" fallaba con "No se pudo subir uno de los archivos":
// el navegador recibía 404 al llamar a una ruta que no existía.
// No es un bug introducido por el cambio de Usuario de esta entrega.
//
// Reglas específicas de este nuevo endpoint (distintas de los logos):
// - Acepta .pdf y .xml (el CFDI y su representación impresa), no
//   imágenes.
// - Tamaño máximo más alto (5 MB) — un PDF de factura puede pesar
//   más que un logo.
// - Sin restricción de rol: cualquier usuario autenticado sube SU
//   PROPIO comprobante (a diferencia de los logos, que solo sube el
//   Administrador).
// - Carpeta propia: wwwroot/uploads/comprobantes.
//
// Los 3 endpoints de logos NO se tocaron.
//
// Fix de esta entrega (4 dic 2026): "comprobantes-transaccion" solo
// aceptaba .pdf/.xml (pensado para el CFDI), pero el diálogo de
// "Comprobar remanente" también sube evidencia por este mismo endpoint
// y esa evidencia es una IMAGEN (foto/captura del depósito). Por eso
// el usuario recibía 400 "Formato no permitido..." y el frontend lo
// mostraba como "No se pudo subir la imagen de evidencia. Intenta de
// nuevo." Se agregan .png/.jpg/.jpeg a las extensiones permitidas de
// este endpoint (los demás endpoints de logos no cambiaron).
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ControlGastos.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ArchivosController : ControllerBase
{
    private static readonly string[] ExtensionesPermitidas = { ".png", ".jpg", ".jpeg", ".svg", ".webp" };
    private const long TamanoMaximoBytes = 1 * 1024 * 1024; // 1 MB

    // .pdf/.xml para el CFDI de comprobación normal; .png/.jpg/.jpeg para
    // la evidencia (foto del depósito) de la devolución de Remanente.
    private static readonly string[] ExtensionesComprobantePermitidas = { ".pdf", ".xml", ".png", ".jpg", ".jpeg" };
    private const long TamanoMaximoComprobanteBytes = 5 * 1024 * 1024; // 5 MB

    private readonly IWebHostEnvironment _entorno;

    public ArchivosController(IWebHostEnvironment entorno)
    {
        _entorno = entorno;
    }

    [HttpPost("comprobantes-transaccion")]
    [RequestSizeLimit(TamanoMaximoComprobanteBytes)]
    public async Task<ActionResult> SubirComprobanteTransaccion(IFormFile archivo)
    {
        if (archivo is null || archivo.Length == 0)
        {
            return BadRequest(new { mensaje = "No se recibió ningún archivo." });
        }

        if (archivo.Length > TamanoMaximoComprobanteBytes)
        {
            return BadRequest(new { mensaje = "El archivo no puede pesar más de 5 MB." });
        }

        var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (!ExtensionesComprobantePermitidas.Contains(extension))
        {
            return BadRequest(new { mensaje = "Formato no permitido. Se aceptan PDF, XML, PNG o JPG." });
        }

        var carpetaDestino = Path.Combine(_entorno.WebRootPath ?? "wwwroot", "uploads", "comprobantes");
        Directory.CreateDirectory(carpetaDestino);

        var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
        var rutaFisica = Path.Combine(carpetaDestino, nombreArchivo);

        using (var stream = new FileStream(rutaFisica, FileMode.Create))
        {
            await archivo.CopyToAsync(stream);
        }

        var urlRelativa = $"/uploads/comprobantes/{nombreArchivo}";
        return Ok(new { url = urlRelativa });
    }

    [HttpPost("logos-banco")]
    [Authorize(Roles = "Administrador")]
    [RequestSizeLimit(TamanoMaximoBytes)]
    public async Task<ActionResult> SubirLogoBanco(IFormFile archivo)
    {
        if (archivo is null || archivo.Length == 0)
        {
            return BadRequest(new { mensaje = "No se recibió ningún archivo." });
        }

        if (archivo.Length > TamanoMaximoBytes)
        {
            return BadRequest(new { mensaje = "El logo no puede pesar más de 1 MB." });
        }

        var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (!ExtensionesPermitidas.Contains(extension))
        {
            return BadRequest(new { mensaje = "Formato no permitido. Usa PNG, JPG, SVG o WEBP." });
        }

        var carpetaDestino = Path.Combine(_entorno.WebRootPath ?? "wwwroot", "uploads", "bancos");
        Directory.CreateDirectory(carpetaDestino);

        var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
        var rutaFisica = Path.Combine(carpetaDestino, nombreArchivo);

        using (var stream = new FileStream(rutaFisica, FileMode.Create))
        {
            await archivo.CopyToAsync(stream);
        }

        var urlRelativa = $"/uploads/bancos/{nombreArchivo}";
        return Ok(new { url = urlRelativa });
    }

    [HttpPost("logos-compania")]
    [Authorize(Roles = "Administrador")]
    [RequestSizeLimit(TamanoMaximoBytes)]
    public async Task<ActionResult> SubirLogoCompania(IFormFile archivo)
    {
        if (archivo is null || archivo.Length == 0)
        {
            return BadRequest(new { mensaje = "No se recibió ningún archivo." });
        }

        if (archivo.Length > TamanoMaximoBytes)
        {
            return BadRequest(new { mensaje = "El logo no puede pesar más de 1 MB." });
        }

        var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (!ExtensionesPermitidas.Contains(extension))
        {
            return BadRequest(new { mensaje = "Formato no permitido. Usa PNG, JPG, SVG o WEBP." });
        }

        var carpetaDestino = Path.Combine(_entorno.WebRootPath ?? "wwwroot", "uploads", "companias");
        Directory.CreateDirectory(carpetaDestino);

        var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
        var rutaFisica = Path.Combine(carpetaDestino, nombreArchivo);

        using (var stream = new FileStream(rutaFisica, FileMode.Create))
        {
            await archivo.CopyToAsync(stream);
        }

        var urlRelativa = $"/uploads/companias/{nombreArchivo}";
        return Ok(new { url = urlRelativa });
    }

    [HttpPost("logos-marca")]
    [Authorize(Roles = "Administrador")]
    [RequestSizeLimit(TamanoMaximoBytes)]
    public async Task<ActionResult> SubirLogoMarca(IFormFile archivo)
    {
        if (archivo is null || archivo.Length == 0)
        {
            return BadRequest(new { mensaje = "No se recibió ningún archivo." });
        }

        if (archivo.Length > TamanoMaximoBytes)
        {
            return BadRequest(new { mensaje = "El logo no puede pesar más de 1 MB." });
        }

        var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (!ExtensionesPermitidas.Contains(extension))
        {
            return BadRequest(new { mensaje = "Formato no permitido. Usa PNG, JPG, SVG o WEBP." });
        }

        var carpetaDestino = Path.Combine(_entorno.WebRootPath ?? "wwwroot", "uploads", "marcas");
        Directory.CreateDirectory(carpetaDestino);

        var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
        var rutaFisica = Path.Combine(carpetaDestino, nombreArchivo);

        using (var stream = new FileStream(rutaFisica, FileMode.Create))
        {
            await archivo.CopyToAsync(stream);
        }

        var urlRelativa = $"/uploads/marcas/{nombreArchivo}";
        return Ok(new { url = urlRelativa });
    }
}
