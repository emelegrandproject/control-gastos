// ============================================================
// REEMPLAZA el archivo existente en:
// ControlGastos.Infrastructure/Security/UsuarioService.cs
// ============================================================
// Cambios de esta entrega (1 dic 2026): Usuario ya no tiene
// CompaniaId/MarcaId/PresupuestoMensual propios. Compañía y Marca se
// resuelven siempre vía u.Proyecto.Marca / u.Proyecto.Marca.Compania,
// por lo que los Include cambian de u.Compania/u.Marca a
// u.Proyecto -> ThenInclude Marca -> ThenInclude Compania.
// ============================================================

using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using ControlGastos.Application.Abstractions;
using ControlGastos.Application.DTOs;
using ControlGastos.Domain.Common;
using ControlGastos.Domain.Entities;
using ControlGastos.Infrastructure.Persistence;

namespace ControlGastos.Infrastructure.Security;

public class UsuarioService : IUsuarioService
{
    private readonly ControlGastosDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IEmailSender _emailSender;

    public UsuarioService(ControlGastosDbContext dbContext, IPasswordHasher passwordHasher, IEmailSender emailSender)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _emailSender = emailSender;
    }

    public async Task<IReadOnlyList<UsuarioResponse>> ListarAsync()
    {
        return await _dbContext.Usuarios
            .AsNoTracking()
            .Include(u => u.Rol)
            .Include(u => u.Proyecto).ThenInclude(p => p.Marca).ThenInclude(m => m.Compania)
            .Select(u => MapearAResponse(u))
            .ToListAsync();
    }

    public async Task<UsuarioResponse?> ObtenerPorIdAsync(int id)
    {
        return await _dbContext.Usuarios
            .AsNoTracking()
            .Include(u => u.Rol)
            .Include(u => u.Proyecto).ThenInclude(p => p.Marca).ThenInclude(m => m.Compania)
            .Where(u => u.Id == id)
            .Select(u => MapearAResponse(u))
            .FirstOrDefaultAsync();
    }

    public async Task<UsuarioDetalleResponse?> ObtenerDetalleAsync(int id)
    {
        return await _dbContext.Usuarios
            .AsNoTracking()
            .Include(u => u.Rol)
            .Include(u => u.Proyecto).ThenInclude(p => p.Marca).ThenInclude(m => m.Compania)
            .Where(u => u.Id == id)
            .Select(u => MapearADetalleResponse(u))
            .FirstOrDefaultAsync();
    }

    public async Task<(UsuarioResponse? Usuario, string? Error)> CrearAsync(CrearUsuarioRequest request)
    {
        if (await _dbContext.Usuarios.AnyAsync(u => u.CorreoCorporativo == request.CorreoCorporativo))
        {
            return (null, "Ya existe un usuario con ese correo corporativo.");
        }

        if (!await _dbContext.Roles.AnyAsync(r => r.Id == request.RolId))
        {
            return (null, "El rol indicado no existe.");
        }

        if (!await _dbContext.Proyectos.AnyAsync(p => p.Id == request.ProyectoId))
        {
            return (null, "El proyecto indicado no existe.");
        }

        if (!await _dbContext.Bancos.AnyAsync(b => b.Id == request.BancoId))
        {
            return (null, "El banco indicado no existe.");
        }

        var errorDatosBancarios = await ValidarDatosBancariosUnicosAsync(
            request.NumeroTarjeta, request.NumeroCuenta, request.ClabeInterbancaria, usuarioIdExcluir: null);
        if (errorDatosBancarios is not null)
        {
            return (null, errorDatosBancarios);
        }

        var usuario = new Usuario
        {
            NombreCompleto = request.NombreCompleto,
            CorreoCorporativo = request.CorreoCorporativo,
            PasswordHash = _passwordHasher.Hash(request.Password),
            RolId = request.RolId,
            ProyectoId = request.ProyectoId,
            BancoId = request.BancoId,
            NumeroCuenta = request.NumeroCuenta,
            ClabeInterbancaria = request.ClabeInterbancaria,
            NumeroTarjeta = request.NumeroTarjeta,
            Activo = true,
            JobCandidateId = request.JobCandidateId,
            FechaCreacion = FechaMexico.Ahora()
        };

        _dbContext.Usuarios.Add(usuario);
        await _dbContext.SaveChangesAsync();

        return (await ObtenerPorIdAsync(usuario.Id), null);
    }

    public async Task<(UsuarioResponse? Usuario, string? Error)> ActualizarAsync(int id, ActualizarUsuarioRequest request)
    {
        var usuario = await _dbContext.Usuarios.FindAsync(id);
        if (usuario is null)
        {
            return (null, "Usuario no encontrado.");
        }

        var correoRepetido = await _dbContext.Usuarios.AnyAsync(u => u.CorreoCorporativo == request.CorreoCorporativo && u.Id != id);
        if (correoRepetido)
        {
            return (null, "Ya existe otro usuario con ese correo corporativo.");
        }

        if (!await _dbContext.Roles.AnyAsync(r => r.Id == request.RolId))
            return (null, "El rol indicado no existe.");

        if (!await _dbContext.Proyectos.AnyAsync(p => p.Id == request.ProyectoId))
            return (null, "El proyecto indicado no existe.");
        if (!await _dbContext.Bancos.AnyAsync(b => b.Id == request.BancoId))
            return (null, "El banco indicado no existe.");

        var errorDatosBancarios = await ValidarDatosBancariosUnicosAsync(
            request.NumeroTarjeta, request.NumeroCuenta, request.ClabeInterbancaria, usuarioIdExcluir: id);
        if (errorDatosBancarios is not null)
        {
            return (null, errorDatosBancarios);
        }

        usuario.NombreCompleto = request.NombreCompleto;
        usuario.CorreoCorporativo = request.CorreoCorporativo;
        usuario.RolId = request.RolId;
        usuario.ProyectoId = request.ProyectoId;
        usuario.BancoId = request.BancoId;
        usuario.NumeroCuenta = request.NumeroCuenta;
        usuario.ClabeInterbancaria = request.ClabeInterbancaria;
        usuario.NumeroTarjeta = request.NumeroTarjeta;
        usuario.JobCandidateId = request.JobCandidateId;

        await _dbContext.SaveChangesAsync();

        return (await ObtenerPorIdAsync(id), null);
    }

    public async Task<(bool Exito, string? Error)> CambiarEstadoAsync(int id, bool activo)
    {
        var usuario = await _dbContext.Usuarios.FindAsync(id);
        if (usuario is null)
        {
            return (false, "Usuario no encontrado.");
        }

        usuario.Activo = activo;
        await _dbContext.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Exito, string? Error)> IniciarReseteoAsync(int id)
    {
        var usuario = await _dbContext.Usuarios.FindAsync(id);
        if (usuario is null)
        {
            return (false, "Usuario no encontrado.");
        }

        await GenerarYEnviarCodigoReseteoAsync(usuario);
        return (true, null);
    }

    public async Task<(bool Exito, string? Error)> IniciarReseteoPorCorreoAsync(string correoCorporativo)
    {
        var usuario = await _dbContext.Usuarios.FirstOrDefaultAsync(u => u.CorreoCorporativo == correoCorporativo);
        if (usuario is null)
        {
            return (false, "Ese usuario no existe, verificar nuevamente o contacta al Administrador");
        }

        await GenerarYEnviarCodigoReseteoAsync(usuario);
        return (true, null);
    }

    public async Task<bool> ExisteCorreoAsync(string correoCorporativo)
    {
        if (string.IsNullOrWhiteSpace(correoCorporativo))
        {
            return false;
        }

        return await _dbContext.Usuarios.AnyAsync(u => u.CorreoCorporativo == correoCorporativo);
    }

    private async Task<string?> ValidarDatosBancariosUnicosAsync(
        string numeroTarjeta, string numeroCuenta, string clabeInterbancaria, int? usuarioIdExcluir)
    {
        var tarjetaRepetida = await _dbContext.Usuarios.AnyAsync(u => u.NumeroTarjeta == numeroTarjeta && u.Id != usuarioIdExcluir);
        if (tarjetaRepetida)
        {
            return "Ese número de tarjeta ya está asignado a otro usuario.";
        }

        var cuentaRepetida = await _dbContext.Usuarios.AnyAsync(u => u.NumeroCuenta == numeroCuenta && u.Id != usuarioIdExcluir);
        if (cuentaRepetida)
        {
            return "Ese número de cuenta ya está asignado a otro usuario.";
        }

        var clabeRepetida = await _dbContext.Usuarios.AnyAsync(u => u.ClabeInterbancaria == clabeInterbancaria && u.Id != usuarioIdExcluir);
        if (clabeRepetida)
        {
            return "Esa CLABE interbancaria ya está asignada a otro usuario.";
        }

        return null;
    }

    private async Task GenerarYEnviarCodigoReseteoAsync(Usuario usuario)
    {
        var codigosAnteriores = await _dbContext.CodigosRecuperacionPassword
            .Where(c => c.UsuarioId == usuario.Id && !c.Usado)
            .ToListAsync();
        foreach (var anterior in codigosAnteriores)
        {
            anterior.Usado = true;
        }

        var codigo = GenerarCodigo();
        _dbContext.CodigosRecuperacionPassword.Add(new CodigoRecuperacionPassword
        {
            UsuarioId = usuario.Id,
            Codigo = codigo,
            FechaExpiracion = FechaMexico.Ahora().AddHours(24),
            Usado = false,
            FechaCreacion = FechaMexico.Ahora()
        });

        usuario.Activo = false;

        await _dbContext.SaveChangesAsync();

        await _emailSender.EnviarCorreoReseteoAsync(usuario.CorreoCorporativo, codigo);
    }

    public async Task<(bool Exito, string? Error)> ResetearContrasenaManualAsync(int id, string nuevaContrasena)
    {
        var usuario = await _dbContext.Usuarios.FindAsync(id);
        if (usuario is null)
        {
            return (false, "Usuario no encontrado.");
        }

        usuario.PasswordHash = _passwordHasher.Hash(nuevaContrasena);
        await _dbContext.SaveChangesAsync();

        return (true, null);
    }

    public async Task<(bool Exito, string? Error)> ActivarCuentaAsync(ActivarCuentaRequest request)
    {
        var usuario = await _dbContext.Usuarios
            .FirstOrDefaultAsync(u => u.CorreoCorporativo == request.CorreoCorporativo);
        if (usuario is null)
        {
            return (false, "Correo o código inválido.");
        }

        var codigo = await _dbContext.CodigosRecuperacionPassword
            .Where(c => c.UsuarioId == usuario.Id && c.Codigo == request.Codigo)
            .OrderByDescending(c => c.FechaCreacion)
            .FirstOrDefaultAsync();

        if (codigo is null)
        {
            return (false, "Correo o código inválido.");
        }

        if (codigo.Usado)
        {
            if (codigo.FechaUso is not null)
            {
                return (false, "Este código ya fue utilizado para activar la cuenta.");
            }
            return (false, "Este código ya no es válido porque se generó uno más reciente. Revisa tu correo más reciente o pide a un administrador que genere uno nuevo.");
        }

        if (codigo.FechaExpiracion < FechaMexico.Ahora())
        {
            return (false, "El código ha expirado. Pide a un administrador que genere uno nuevo.");
        }

        codigo.Usado = true;
        codigo.FechaUso = FechaMexico.Ahora();
        usuario.PasswordHash = _passwordHasher.Hash(request.NuevaContrasena);
        usuario.Activo = true;

        await _dbContext.SaveChangesAsync();

        return (true, null);
    }

    private static string GenerarCodigo()
    {
        const string caracteres = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789.$";
        var bytes = RandomNumberGenerator.GetBytes(8);
        var resultado = new char[8];
        for (var i = 0; i < 8; i++)
        {
            resultado[i] = caracteres[bytes[i] % caracteres.Length];
        }
        return new string(resultado);
    }

    private static UsuarioResponse MapearAResponse(Usuario u) => new()
    {
        Id = u.Id,
        NombreCompleto = u.NombreCompleto,
        CorreoCorporativo = u.CorreoCorporativo,
        Rol = u.Rol.Nombre,
        Compania = u.Proyecto.Marca.Compania.Nombre,
        MarcaId = u.Proyecto.MarcaId,
        Marca = u.Proyecto.Marca.Nombre,
        Proyecto = u.Proyecto.Nombre,
        CentroCostoId = u.CentroCostoId,
        CuotaIndividual = u.CuotaIndividual,
        Activo = u.Activo,
        FechaCreacion = u.FechaCreacion
    };

    private static UsuarioDetalleResponse MapearADetalleResponse(Usuario u) => new()
    {
        Id = u.Id,
        NombreCompleto = u.NombreCompleto,
        CorreoCorporativo = u.CorreoCorporativo,
        RolId = u.RolId,
        Rol = u.Rol.Nombre,
        CompaniaId = u.Proyecto.Marca.CompaniaId,
        Compania = u.Proyecto.Marca.Compania.Nombre,
        MarcaId = u.Proyecto.MarcaId,
        Marca = u.Proyecto.Marca.Nombre,
        ProyectoId = u.ProyectoId,
        Proyecto = u.Proyecto.Nombre,
        BancoId = u.BancoId,
        NumeroCuenta = u.NumeroCuenta,
        ClabeInterbancaria = u.ClabeInterbancaria,
        NumeroTarjeta = u.NumeroTarjeta,
        Activo = u.Activo,
        JobCandidateId = u.JobCandidateId,
        FechaCreacion = u.FechaCreacion
    };
}
