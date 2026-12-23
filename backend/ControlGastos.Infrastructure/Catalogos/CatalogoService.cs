// ============================================================
// REEMPLAZA: ControlGastos.Infrastructure/Catalogos/CatalogoService.cs
// ============================================================
// Único cambio de esta entrega (16 dic 2026, fix bug Clave vacía en
// Catálogo de productos SAT): en los 3 lugares donde se arma el DTO
// CatalogoProductoSATResponse (ListarCatalogoProductosSATAdminAsync,
// CrearCatalogoProductoSATAsync, ActualizarCatalogoProductoSATAsync) se
// cambia la propiedad del DTO de "ClaveProductoServicio" a "ClaveServicio",
// para que coincida con lo que el frontend espera (claveServicio en JSON).
// El campo de la ENTIDAD (p.ClaveProductoServicio) no cambia — solo se
// reasigna a una propiedad del DTO con otro nombre. Nada más del archivo
// (Compañías, Marcas, Proyectos, Roles, Bancos, Tipos de gasto, Centros de
// Costo, Catálogo de gasto por trabajador, AprobadorMarcas) se modificó.
// ============================================================

using Microsoft.EntityFrameworkCore;
using ControlGastos.Application.Abstractions;
using ControlGastos.Application.DTOs;
using ControlGastos.Domain.Common;
using ControlGastos.Domain.Entities;
using ControlGastos.Infrastructure.Persistence;

namespace ControlGastos.Infrastructure.Catalogos;

public class CatalogoService : ICatalogoService
{
    private readonly ControlGastosDbContext _dbContext;

    // Nombres de los 2 roles que pueden ser Aprobador de una Marca.
    // Deben coincidir exactamente con el campo Roles.Nombre.
    private static readonly string[] RolesAprobadores = { "Aprobador Coordinador", "Aprobador Ejecutivo" };

    public CatalogoService(ControlGastosDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // ===== Compañías =====

    public async Task<IReadOnlyList<CompaniaResponse>> ListarCompaniasAsync()
    {
        return await _dbContext.Companias
            .Where(c => c.Activo)
            .OrderBy(c => c.Nombre)
            .Select(c => new CompaniaResponse { Id = c.Id, Nombre = c.Nombre })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<CompaniaResponse>> ListarCompaniasAdminAsync()
    {
        return await _dbContext.Companias
            .OrderBy(c => c.Nombre)
            .Select(c => new CompaniaResponse
            {
                Id = c.Id,
                Nombre = c.Nombre,
                NombreCorto = c.NombreCorto,
                RFC = c.RFC,
                Actividad = c.Actividad,
                LogoUrl = c.LogoUrl,
                Activo = c.Activo,
                FechaCreacion = c.FechaCreacion
            })
            .ToListAsync();
    }

    public async Task<(CompaniaResponse? compania, string? error)> CrearCompaniaAsync(CrearCompaniaRequest request)
    {
        var rfcDuplicado = await _dbContext.Companias.AnyAsync(c => c.RFC == request.RFC);
        if (rfcDuplicado)
        {
            return (null, "Ya existe una compañía con ese RFC.");
        }

        var compania = new Compania
        {
            Nombre = request.Nombre,
            NombreCorto = request.NombreCorto,
            RFC = request.RFC,
            Actividad = request.Actividad,
            Activo = true,
            FechaCreacion = FechaMexico.Ahora()
        };

        _dbContext.Companias.Add(compania);
        await _dbContext.SaveChangesAsync();

        return (new CompaniaResponse
        {
            Id = compania.Id,
            Nombre = compania.Nombre,
            NombreCorto = compania.NombreCorto,
            RFC = compania.RFC,
            Actividad = compania.Actividad,
            LogoUrl = compania.LogoUrl,
            Activo = compania.Activo,
            FechaCreacion = compania.FechaCreacion
        }, null);
    }

    public async Task<(CompaniaResponse? compania, string? error)> ActualizarCompaniaAsync(int id, ActualizarCompaniaRequest request)
    {
        var compania = await _dbContext.Companias.FindAsync(id);
        if (compania is null)
        {
            return (null, "Compañía no encontrada.");
        }

        var rfcDuplicado = await _dbContext.Companias.AnyAsync(c => c.RFC == request.RFC && c.Id != id);
        if (rfcDuplicado)
        {
            return (null, "Ya existe otra compañía con ese RFC.");
        }

        compania.Nombre = request.Nombre;
        compania.NombreCorto = request.NombreCorto;
        compania.RFC = request.RFC;
        compania.Actividad = request.Actividad;

        await _dbContext.SaveChangesAsync();

        return (new CompaniaResponse
        {
            Id = compania.Id,
            Nombre = compania.Nombre,
            NombreCorto = compania.NombreCorto,
            RFC = compania.RFC,
            Actividad = compania.Actividad,
            LogoUrl = compania.LogoUrl,
            Activo = compania.Activo,
            FechaCreacion = compania.FechaCreacion
        }, null);
    }

    public async Task<(bool exito, string? error)> CambiarEstadoCompaniaAsync(int id, bool activo)
    {
        var compania = await _dbContext.Companias.FindAsync(id);
        if (compania is null)
        {
            return (false, "Compañía no encontrada.");
        }

        compania.Activo = activo;
        await _dbContext.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(CompaniaResponse? compania, string? logoUrlAnterior, string? error)> AsignarLogoCompaniaAsync(int id, AsignarLogoCompaniaRequest request)
    {
        var compania = await _dbContext.Companias.FindAsync(id);
        if (compania is null)
        {
            return (null, null, "Compañía no encontrada.");
        }

        var logoUrlAnterior = compania.LogoUrl;

        compania.LogoUrl = request.LogoUrl;
        await _dbContext.SaveChangesAsync();

        return (new CompaniaResponse
        {
            Id = compania.Id,
            Nombre = compania.Nombre,
            NombreCorto = compania.NombreCorto,
            RFC = compania.RFC,
            Actividad = compania.Actividad,
            LogoUrl = compania.LogoUrl,
            Activo = compania.Activo,
            FechaCreacion = compania.FechaCreacion
        }, logoUrlAnterior, null);
    }

    // ===== Marcas =====

    public async Task<IReadOnlyList<MarcaResponse>> ListarMarcasAsync(int? companiaId)
    {
        var query = _dbContext.Marcas.Where(m => m.Activo);

        if (companiaId.HasValue)
        {
            query = query.Where(m => m.CompaniaId == companiaId.Value);
        }

        return await query
            .OrderBy(m => m.Nombre)
            .Select(m => new MarcaResponse { Id = m.Id, Nombre = m.Nombre, CompaniaId = m.CompaniaId })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<MarcaResponse>> ListarMarcasAdminAsync(int? companiaId)
    {
        var query = _dbContext.Marcas.Include(m => m.Compania).AsQueryable();

        if (companiaId.HasValue)
        {
            query = query.Where(m => m.CompaniaId == companiaId.Value);
        }

        return await query
            .OrderBy(m => m.Nombre)
            .Select(m => new MarcaResponse
            {
                Id = m.Id,
                Nombre = m.Nombre,
                NombreCorto = m.NombreCorto,
                RFC = m.RFC,
                LogoUrl = m.LogoUrl,
                CompaniaId = m.CompaniaId,
                Compania = m.Compania.Nombre,
                CompaniaLogoUrl = m.Compania.LogoUrl,
                Activo = m.Activo,
                FechaCreacion = m.FechaCreacion
            })
            .ToListAsync();
    }

    public async Task<(MarcaResponse? marca, string? error)> CrearMarcaAsync(CrearMarcaRequest request)
    {
        var companiaExiste = await _dbContext.Companias.AnyAsync(c => c.Id == request.CompaniaId);
        if (!companiaExiste)
        {
            return (null, "La compañía seleccionada no existe.");
        }

        var rfcDuplicado = await _dbContext.Marcas.AnyAsync(m => m.RFC == request.RFC);
        if (rfcDuplicado)
        {
            return (null, "Ya existe una marca con ese RFC.");
        }

        var marca = new Marca
        {
            Nombre = request.Nombre,
            NombreCorto = request.NombreCorto,
            RFC = request.RFC,
            CompaniaId = request.CompaniaId,
            Activo = true,
            FechaCreacion = FechaMexico.Ahora()
        };

        _dbContext.Marcas.Add(marca);
        await _dbContext.SaveChangesAsync();
        await _dbContext.Entry(marca).Reference(m => m.Compania).LoadAsync();

        return (new MarcaResponse
        {
            Id = marca.Id,
            Nombre = marca.Nombre,
            NombreCorto = marca.NombreCorto,
            RFC = marca.RFC,
            LogoUrl = marca.LogoUrl,
            CompaniaId = marca.CompaniaId,
            Compania = marca.Compania.Nombre,
            CompaniaLogoUrl = marca.Compania.LogoUrl,
            Activo = marca.Activo,
            FechaCreacion = marca.FechaCreacion
        }, null);
    }

    public async Task<(MarcaResponse? marca, string? error)> ActualizarMarcaAsync(int id, ActualizarMarcaRequest request)
    {
        var marca = await _dbContext.Marcas.Include(m => m.Compania).FirstOrDefaultAsync(m => m.Id == id);
        if (marca is null)
        {
            return (null, "Marca no encontrada.");
        }

        var companiaExiste = await _dbContext.Companias.AnyAsync(c => c.Id == request.CompaniaId);
        if (!companiaExiste)
        {
            return (null, "La compañía seleccionada no existe.");
        }

        var rfcDuplicado = await _dbContext.Marcas.AnyAsync(m => m.RFC == request.RFC && m.Id != id);
        if (rfcDuplicado)
        {
            return (null, "Ya existe otra marca con ese RFC.");
        }

        marca.Nombre = request.Nombre;
        marca.NombreCorto = request.NombreCorto;
        marca.RFC = request.RFC;

        if (marca.CompaniaId != request.CompaniaId)
        {
            marca.CompaniaId = request.CompaniaId;
            await _dbContext.SaveChangesAsync();
            await _dbContext.Entry(marca).Reference(m => m.Compania).LoadAsync();
        }
        else
        {
            await _dbContext.SaveChangesAsync();
        }

        return (new MarcaResponse
        {
            Id = marca.Id,
            Nombre = marca.Nombre,
            NombreCorto = marca.NombreCorto,
            RFC = marca.RFC,
            LogoUrl = marca.LogoUrl,
            CompaniaId = marca.CompaniaId,
            Compania = marca.Compania.Nombre,
            CompaniaLogoUrl = marca.Compania.LogoUrl,
            Activo = marca.Activo,
            FechaCreacion = marca.FechaCreacion
        }, null);
    }

    public async Task<(bool exito, string? error)> CambiarEstadoMarcaAsync(int id, bool activo)
    {
        var marca = await _dbContext.Marcas.FindAsync(id);
        if (marca is null)
        {
            return (false, "Marca no encontrada.");
        }

        marca.Activo = activo;
        await _dbContext.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(MarcaResponse? marca, string? logoUrlAnterior, string? error)> AsignarLogoMarcaAsync(int id, AsignarLogoMarcaRequest request)
    {
        var marca = await _dbContext.Marcas.Include(m => m.Compania).FirstOrDefaultAsync(m => m.Id == id);
        if (marca is null)
        {
            return (null, null, "Marca no encontrada.");
        }

        var logoUrlAnterior = marca.LogoUrl;

        marca.LogoUrl = request.LogoUrl;
        await _dbContext.SaveChangesAsync();

        return (new MarcaResponse
        {
            Id = marca.Id,
            Nombre = marca.Nombre,
            NombreCorto = marca.NombreCorto,
            RFC = marca.RFC,
            LogoUrl = marca.LogoUrl,
            CompaniaId = marca.CompaniaId,
            Compania = marca.Compania.Nombre,
            CompaniaLogoUrl = marca.Compania.LogoUrl,
            Activo = marca.Activo,
            FechaCreacion = marca.FechaCreacion
        }, logoUrlAnterior, null);
    }

    // ===== Proyectos =====

    public async Task<IReadOnlyList<ProyectoResponse>> ListarProyectosAsync(int? marcaId)
    {
        var query = _dbContext.Proyectos.Where(p => p.Activo);

        if (marcaId.HasValue)
        {
            query = query.Where(p => p.MarcaId == marcaId.Value);
        }

        return await query
            .OrderBy(p => p.Nombre)
            .Select(p => new ProyectoResponse { Id = p.Id, Nombre = p.Nombre, MarcaId = p.MarcaId })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<ProyectoResponse>> ListarProyectosAdminAsync(int? marcaId)
    {
        var query = _dbContext.Proyectos.Include(p => p.Marca).AsQueryable();

        if (marcaId.HasValue)
        {
            query = query.Where(p => p.MarcaId == marcaId.Value);
        }

        return await query
            .OrderBy(p => p.Nombre)
            .Select(p => new ProyectoResponse
            {
                Id = p.Id,
                Nombre = p.Nombre,
                Notificacion = p.Notificacion,
                MarcaId = p.MarcaId,
                Marca = p.Marca.Nombre,
                MarcaLogoUrl = p.Marca.LogoUrl,
                Activo = p.Activo,
                FechaCreacion = p.FechaCreacion
            })
            .ToListAsync();
    }

    public async Task<(ProyectoResponse? proyecto, string? error)> CrearProyectoAsync(CrearProyectoRequest request)
    {
        var marcaExiste = await _dbContext.Marcas.AnyAsync(m => m.Id == request.MarcaId);
        if (!marcaExiste)
        {
            return (null, "La marca seleccionada no existe.");
        }

        var duplicado = await _dbContext.Proyectos.AnyAsync(p => p.Nombre == request.Nombre && p.MarcaId == request.MarcaId);
        if (duplicado)
        {
            return (null, "No se puede insertar el mismo proyecto y marca, favor de verificar o contactar al Administrador");
        }

        var proyecto = new Proyecto
        {
            Nombre = request.Nombre,
            Notificacion = request.Notificacion,
            MarcaId = request.MarcaId,
            Activo = true,
            FechaCreacion = FechaMexico.Ahora()
        };

        _dbContext.Proyectos.Add(proyecto);
        await _dbContext.SaveChangesAsync();
        await _dbContext.Entry(proyecto).Reference(p => p.Marca).LoadAsync();

        return (new ProyectoResponse
        {
            Id = proyecto.Id,
            Nombre = proyecto.Nombre,
            Notificacion = proyecto.Notificacion,
            MarcaId = proyecto.MarcaId,
            Marca = proyecto.Marca.Nombre,
            MarcaLogoUrl = proyecto.Marca.LogoUrl,
            Activo = proyecto.Activo,
            FechaCreacion = proyecto.FechaCreacion
        }, null);
    }

    public async Task<(ProyectoResponse? proyecto, string? error)> ActualizarProyectoAsync(int id, ActualizarProyectoRequest request)
    {
        var proyecto = await _dbContext.Proyectos.Include(p => p.Marca).FirstOrDefaultAsync(p => p.Id == id);
        if (proyecto is null)
        {
            return (null, "Proyecto no encontrado.");
        }

        var marcaExiste = await _dbContext.Marcas.AnyAsync(m => m.Id == request.MarcaId);
        if (!marcaExiste)
        {
            return (null, "La marca seleccionada no existe.");
        }

        var duplicado = await _dbContext.Proyectos.AnyAsync(p => p.Nombre == request.Nombre && p.MarcaId == request.MarcaId && p.Id != id);
        if (duplicado)
        {
            return (null, "No se puede insertar el mismo proyecto y marca, favor de verificar o contactar al Administrador");
        }

        proyecto.Nombre = request.Nombre;
        proyecto.Notificacion = request.Notificacion;

        if (proyecto.MarcaId != request.MarcaId)
        {
            proyecto.MarcaId = request.MarcaId;
            await _dbContext.SaveChangesAsync();
            await _dbContext.Entry(proyecto).Reference(p => p.Marca).LoadAsync();
        }
        else
        {
            await _dbContext.SaveChangesAsync();
        }

        return (new ProyectoResponse
        {
            Id = proyecto.Id,
            Nombre = proyecto.Nombre,
            Notificacion = proyecto.Notificacion,
            MarcaId = proyecto.MarcaId,
            Marca = proyecto.Marca.Nombre,
            MarcaLogoUrl = proyecto.Marca.LogoUrl,
            Activo = proyecto.Activo,
            FechaCreacion = proyecto.FechaCreacion
        }, null);
    }

    public async Task<(bool exito, string? error)> CambiarEstadoProyectoAsync(int id, bool activo)
    {
        var proyecto = await _dbContext.Proyectos.FindAsync(id);
        if (proyecto is null)
        {
            return (false, "Proyecto no encontrado.");
        }

        proyecto.Activo = activo;
        await _dbContext.SaveChangesAsync();
        return (true, null);
    }

    // ===== Roles =====

    public async Task<IReadOnlyList<RolResponse>> ListarRolesAsync()
    {
        return await _dbContext.Roles
            .Where(r => r.Activo)
            .OrderBy(r => r.Nombre)
            .Select(r => new RolResponse { Id = r.Id, Nombre = r.Nombre, Activo = r.Activo, FechaCreacion = r.FechaCreacion })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<RolResponse>> ListarRolesAdminAsync()
    {
        return await _dbContext.Roles
            .OrderBy(r => r.Nombre)
            .Select(r => new RolResponse { Id = r.Id, Nombre = r.Nombre, Activo = r.Activo, FechaCreacion = r.FechaCreacion })
            .ToListAsync();
    }

    public async Task<(RolResponse? rol, string? error)> CrearRolAsync(CrearRolRequest request)
    {
        var duplicado = await _dbContext.Roles.AnyAsync(r => r.Nombre == request.Nombre);
        if (duplicado)
        {
            return (null, "Ya existe un rol con ese nombre.");
        }

        var rol = new Rol
        {
            Nombre = request.Nombre,
            Activo = true,
            FechaCreacion = FechaMexico.Ahora()
        };

        _dbContext.Roles.Add(rol);
        await _dbContext.SaveChangesAsync();

        return (new RolResponse { Id = rol.Id, Nombre = rol.Nombre, Activo = rol.Activo, FechaCreacion = rol.FechaCreacion }, null);
    }

    public async Task<(RolResponse? rol, string? error)> ActualizarRolAsync(int id, ActualizarRolRequest request)
    {
        var rol = await _dbContext.Roles.FindAsync(id);
        if (rol is null)
        {
            return (null, "Rol no encontrado.");
        }

        var duplicado = await _dbContext.Roles.AnyAsync(r => r.Nombre == request.Nombre && r.Id != id);
        if (duplicado)
        {
            return (null, "Ya existe otro rol con ese nombre.");
        }

        rol.Nombre = request.Nombre;
        await _dbContext.SaveChangesAsync();

        return (new RolResponse { Id = rol.Id, Nombre = rol.Nombre, Activo = rol.Activo, FechaCreacion = rol.FechaCreacion }, null);
    }

    public async Task<(bool exito, string? error)> CambiarEstadoRolAsync(int id, bool activo)
    {
        var rol = await _dbContext.Roles.FindAsync(id);
        if (rol is null)
        {
            return (false, "Rol no encontrado.");
        }

        rol.Activo = activo;
        await _dbContext.SaveChangesAsync();
        return (true, null);
    }

    // ===== Bancos =====

    public async Task<IReadOnlyList<BancoResponse>> ListarBancosAsync()
    {
        return await _dbContext.Bancos
            .Where(b => b.Activo)
            .OrderBy(b => b.Nombre)
            .Select(b => new BancoResponse { Id = b.Id, Nombre = b.Nombre, LogoUrl = b.LogoUrl, Activo = b.Activo, FechaCreacion = b.FechaCreacion })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<BancoResponse>> ListarBancosAdminAsync()
    {
        return await _dbContext.Bancos
            .OrderBy(b => b.Nombre)
            .Select(b => new BancoResponse { Id = b.Id, Nombre = b.Nombre, LogoUrl = b.LogoUrl, Activo = b.Activo, FechaCreacion = b.FechaCreacion })
            .ToListAsync();
    }

    public async Task<(BancoResponse? banco, string? error)> CrearBancoAsync(CrearBancoRequest request)
    {
        var duplicado = await _dbContext.Bancos.AnyAsync(b => b.Nombre == request.Nombre);
        if (duplicado)
        {
            return (null, "Ya existe un banco con ese nombre.");
        }

        var banco = new Banco
        {
            Nombre = request.Nombre,
            Activo = true,
            FechaCreacion = FechaMexico.Ahora()
        };

        _dbContext.Bancos.Add(banco);
        await _dbContext.SaveChangesAsync();

        return (new BancoResponse { Id = banco.Id, Nombre = banco.Nombre, LogoUrl = banco.LogoUrl, Activo = banco.Activo, FechaCreacion = banco.FechaCreacion }, null);
    }

    public async Task<(BancoResponse? banco, string? error)> ActualizarBancoAsync(int id, ActualizarBancoRequest request)
    {
        var banco = await _dbContext.Bancos.FindAsync(id);
        if (banco is null)
        {
            return (null, "Banco no encontrado.");
        }

        var duplicado = await _dbContext.Bancos.AnyAsync(b => b.Nombre == request.Nombre && b.Id != id);
        if (duplicado)
        {
            return (null, "Ya existe otro banco con ese nombre.");
        }

        banco.Nombre = request.Nombre;
        await _dbContext.SaveChangesAsync();

        return (new BancoResponse { Id = banco.Id, Nombre = banco.Nombre, LogoUrl = banco.LogoUrl, Activo = banco.Activo, FechaCreacion = banco.FechaCreacion }, null);
    }

    public async Task<(bool exito, string? error)> CambiarEstadoBancoAsync(int id, bool activo)
    {
        var banco = await _dbContext.Bancos.FindAsync(id);
        if (banco is null)
        {
            return (false, "Banco no encontrado.");
        }

        banco.Activo = activo;
        await _dbContext.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(BancoResponse? banco, string? logoUrlAnterior, string? error)> AsignarLogoBancoAsync(int id, AsignarLogoBancoRequest request)
    {
        var banco = await _dbContext.Bancos.FindAsync(id);
        if (banco is null)
        {
            return (null, null, "Banco no encontrado.");
        }

        var logoUrlAnterior = banco.LogoUrl;

        banco.LogoUrl = request.LogoUrl;
        await _dbContext.SaveChangesAsync();

        return (new BancoResponse { Id = banco.Id, Nombre = banco.Nombre, LogoUrl = banco.LogoUrl, Activo = banco.Activo, FechaCreacion = banco.FechaCreacion }, logoUrlAnterior, null);
    }

    // ===== Tipos de gasto =====

    public async Task<IReadOnlyList<TipoDeGastoResponse>> ListarTiposDeGastoAsync()
    {
        return await _dbContext.TipoDeGasto
            .Where(t => t.Activo)
            .OrderBy(t => t.Nombre)
            .Select(t => new TipoDeGastoResponse { Id = t.Id, Nombre = t.Nombre, Activo = t.Activo, FechaCreacion = t.FechaCreacion })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<TipoDeGastoResponse>> ListarTiposDeGastoAdminAsync()
    {
        return await _dbContext.TipoDeGasto
            .OrderBy(t => t.Nombre)
            .Select(t => new TipoDeGastoResponse { Id = t.Id, Nombre = t.Nombre, Activo = t.Activo, FechaCreacion = t.FechaCreacion })
            .ToListAsync();
    }

    public async Task<(TipoDeGastoResponse? tipoDeGasto, string? error)> CrearTipoDeGastoAsync(CrearTipoDeGastoRequest request)
    {
        var duplicado = await _dbContext.TipoDeGasto.AnyAsync(t => t.Nombre == request.Nombre);
        if (duplicado)
        {
            return (null, "Ya existe un tipo de gasto con ese nombre.");
        }

        var tipoDeGasto = new TipoDeGasto
        {
            Nombre = request.Nombre,
            Activo = true,
            FechaCreacion = FechaMexico.Ahora()
        };

        _dbContext.TipoDeGasto.Add(tipoDeGasto);
        await _dbContext.SaveChangesAsync();

        return (new TipoDeGastoResponse { Id = tipoDeGasto.Id, Nombre = tipoDeGasto.Nombre, Activo = tipoDeGasto.Activo, FechaCreacion = tipoDeGasto.FechaCreacion }, null);
    }

    public async Task<(TipoDeGastoResponse? tipoDeGasto, string? error)> ActualizarTipoDeGastoAsync(int id, ActualizarTipoDeGastoRequest request)
    {
        var tipoDeGasto = await _dbContext.TipoDeGasto.FindAsync(id);
        if (tipoDeGasto is null)
        {
            return (null, "Tipo de gasto no encontrado.");
        }

        var duplicado = await _dbContext.TipoDeGasto.AnyAsync(t => t.Nombre == request.Nombre && t.Id != id);
        if (duplicado)
        {
            return (null, "Ya existe otro tipo de gasto con ese nombre.");
        }

        tipoDeGasto.Nombre = request.Nombre;
        await _dbContext.SaveChangesAsync();

        return (new TipoDeGastoResponse { Id = tipoDeGasto.Id, Nombre = tipoDeGasto.Nombre, Activo = tipoDeGasto.Activo, FechaCreacion = tipoDeGasto.FechaCreacion }, null);
    }

    public async Task<(bool exito, string? error)> CambiarEstadoTipoDeGastoAsync(int id, bool activo)
    {
        var tipoDeGasto = await _dbContext.TipoDeGasto.FindAsync(id);
        if (tipoDeGasto is null)
        {
            return (false, "Tipo de gasto no encontrado.");
        }

        tipoDeGasto.Activo = activo;
        await _dbContext.SaveChangesAsync();
        return (true, null);
    }

    // ===== Catálogo de productos SAT =====

    public async Task<IReadOnlyList<CatalogoProductoSATResponse>> ListarCatalogoProductosSATAdminAsync(int? tipoDeGastoId)
    {
        var query = _dbContext.CatalogoProductosSAT.Include(p => p.TipoDeGasto).AsQueryable();

        if (tipoDeGastoId.HasValue)
        {
            query = query.Where(p => p.TipoDeGastoId == tipoDeGastoId.Value);
        }

        return await query
            .OrderBy(p => p.Nombre)
            .Select(p => new CatalogoProductoSATResponse
            {
                Id = p.Id,
                ClaveServicio = p.ClaveProductoServicio,
                Nombre = p.Nombre,
                TipoDeGastoId = p.TipoDeGastoId,
                TipoDeGasto = p.TipoDeGasto.Nombre,
                Activo = p.Activo
            })
            .ToListAsync();
    }

    public async Task<(CatalogoProductoSATResponse? producto, string? error)> CrearCatalogoProductoSATAsync(CrearCatalogoProductoSATRequest request)
    {
        var tipoDeGastoExiste = await _dbContext.TipoDeGasto.AnyAsync(t => t.Id == request.TipoDeGastoId);
        if (!tipoDeGastoExiste)
        {
            return (null, "El tipo de gasto seleccionado no existe.");
        }

        var duplicado = await _dbContext.CatalogoProductosSAT
            .AnyAsync(p => p.ClaveProductoServicio == request.ClaveProductoServicio && p.TipoDeGastoId == request.TipoDeGastoId);
        if (duplicado)
        {
            return (null, "Ya existe ese código SAT para el tipo de gasto seleccionado.");
        }

        var producto = new CatalogoProductoSAT
        {
            ClaveProductoServicio = request.ClaveProductoServicio,
            Nombre = request.Nombre,
            TipoDeGastoId = request.TipoDeGastoId,
            Activo = true
        };

        _dbContext.CatalogoProductosSAT.Add(producto);
        await _dbContext.SaveChangesAsync();
        await _dbContext.Entry(producto).Reference(p => p.TipoDeGasto).LoadAsync();

        return (new CatalogoProductoSATResponse
        {
            Id = producto.Id,
            ClaveServicio = producto.ClaveProductoServicio,
            Nombre = producto.Nombre,
            TipoDeGastoId = producto.TipoDeGastoId,
            TipoDeGasto = producto.TipoDeGasto.Nombre,
            Activo = producto.Activo
        }, null);
    }

    public async Task<(CatalogoProductoSATResponse? producto, string? error)> ActualizarCatalogoProductoSATAsync(int id, ActualizarCatalogoProductoSATRequest request)
    {
        var producto = await _dbContext.CatalogoProductosSAT.Include(p => p.TipoDeGasto).FirstOrDefaultAsync(p => p.Id == id);
        if (producto is null)
        {
            return (null, "Registro no encontrado.");
        }

        var tipoDeGastoExiste = await _dbContext.TipoDeGasto.AnyAsync(t => t.Id == request.TipoDeGastoId);
        if (!tipoDeGastoExiste)
        {
            return (null, "El tipo de gasto seleccionado no existe.");
        }

        var duplicado = await _dbContext.CatalogoProductosSAT
            .AnyAsync(p => p.ClaveProductoServicio == request.ClaveProductoServicio && p.TipoDeGastoId == request.TipoDeGastoId && p.Id != id);
        if (duplicado)
        {
            return (null, "Ya existe ese código SAT para el tipo de gasto seleccionado.");
        }

        producto.ClaveProductoServicio = request.ClaveProductoServicio;
        producto.Nombre = request.Nombre;

        if (producto.TipoDeGastoId != request.TipoDeGastoId)
        {
            producto.TipoDeGastoId = request.TipoDeGastoId;
            await _dbContext.SaveChangesAsync();
            await _dbContext.Entry(producto).Reference(p => p.TipoDeGasto).LoadAsync();
        }
        else
        {
            await _dbContext.SaveChangesAsync();
        }

        return (new CatalogoProductoSATResponse
        {
            Id = producto.Id,
            ClaveServicio = producto.ClaveProductoServicio,
            Nombre = producto.Nombre,
            TipoDeGastoId = producto.TipoDeGastoId,
            TipoDeGasto = producto.TipoDeGasto.Nombre,
            Activo = producto.Activo
        }, null);
    }

    public async Task<(bool exito, string? error)> CambiarEstadoCatalogoProductoSATAsync(int id, bool activo)
    {
        var producto = await _dbContext.CatalogoProductosSAT.FindAsync(id);
        if (producto is null)
        {
            return (false, "Registro no encontrado.");
        }

        producto.Activo = activo;
        await _dbContext.SaveChangesAsync();
        return (true, null);
    }

    // ===== Catálogo de gasto por trabajador =====

    public async Task<IReadOnlyList<CatalogoGastoTrabajadorResponse>> ListarCatalogoGastoTrabajadorAsync()
    {
        var query =
            from c in _dbContext.CatalogoGastoTrabajador
            join p in _dbContext.Proyectos on c.ProyectoId equals p.Id
            orderby c.FechaCreacion descending
            select new CatalogoGastoTrabajadorResponse
            {
                Id = c.Id,
                UsuarioId = c.UsuarioId,
                Usuario = c.Usuario.NombreCompleto,
                TipoDeGastoId = c.TipoDeGastoId,
                TipoDeGasto = c.TipoDeGasto.Nombre,
                ProyectoId = c.ProyectoId,
                Proyecto = p.Nombre,
                Monto = c.Monto,
                FechaCreacion = c.FechaCreacion
            };

        return await query.ToListAsync();
    }

    public async Task<(CatalogoGastoTrabajadorResponse? registro, string? error)> CrearCatalogoGastoTrabajadorAsync(CrearCatalogoGastoTrabajadorRequest request)
    {
        var usuarioExiste = await _dbContext.Usuarios.AnyAsync(u => u.Id == request.UsuarioId);
        if (!usuarioExiste)
        {
            return (null, "El usuario seleccionado no existe.");
        }

        var tipoDeGastoExiste = await _dbContext.TipoDeGasto.AnyAsync(t => t.Id == request.TipoDeGastoId);
        if (!tipoDeGastoExiste)
        {
            return (null, "El tipo de gasto seleccionado no existe.");
        }

        var proyecto = await _dbContext.Proyectos.FindAsync(request.ProyectoId);
        if (proyecto is null)
        {
            return (null, "El proyecto seleccionado no existe.");
        }

        var duplicado = await _dbContext.CatalogoGastoTrabajador
            .AnyAsync(c => c.UsuarioId == request.UsuarioId && c.TipoDeGastoId == request.TipoDeGastoId);
        if (duplicado)
        {
            return (null, "Ese usuario ya tiene asignado ese tipo de gasto.");
        }

        var registro = new CatalogoGastoTrabajador
        {
            UsuarioId = request.UsuarioId,
            TipoDeGastoId = request.TipoDeGastoId,
            ProyectoId = request.ProyectoId,
            Monto = request.Monto,
            FechaCreacion = FechaMexico.Ahora()
        };

        _dbContext.CatalogoGastoTrabajador.Add(registro);
        await _dbContext.SaveChangesAsync();
        await _dbContext.Entry(registro).Reference(c => c.Usuario).LoadAsync();
        await _dbContext.Entry(registro).Reference(c => c.TipoDeGasto).LoadAsync();

        return (new CatalogoGastoTrabajadorResponse
        {
            Id = registro.Id,
            UsuarioId = registro.UsuarioId,
            Usuario = registro.Usuario.NombreCompleto,
            TipoDeGastoId = registro.TipoDeGastoId,
            TipoDeGasto = registro.TipoDeGasto.Nombre,
            ProyectoId = registro.ProyectoId,
            Proyecto = proyecto.Nombre,
            Monto = registro.Monto,
            FechaCreacion = registro.FechaCreacion
        }, null);
    }

    public async Task<(CatalogoGastoTrabajadorResponse? registro, string? error)> ActualizarCatalogoGastoTrabajadorAsync(int id, ActualizarCatalogoGastoTrabajadorRequest request)
    {
        var registro = await _dbContext.CatalogoGastoTrabajador
            .Include(c => c.Usuario)
            .Include(c => c.TipoDeGasto)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (registro is null)
        {
            return (null, "Registro no encontrado.");
        }

        var usuarioExiste = await _dbContext.Usuarios.AnyAsync(u => u.Id == request.UsuarioId);
        if (!usuarioExiste)
        {
            return (null, "El usuario seleccionado no existe.");
        }

        var tipoDeGastoExiste = await _dbContext.TipoDeGasto.AnyAsync(t => t.Id == request.TipoDeGastoId);
        if (!tipoDeGastoExiste)
        {
            return (null, "El tipo de gasto seleccionado no existe.");
        }

        var proyecto = await _dbContext.Proyectos.FindAsync(request.ProyectoId);
        if (proyecto is null)
        {
            return (null, "El proyecto seleccionado no existe.");
        }

        var duplicado = await _dbContext.CatalogoGastoTrabajador
            .AnyAsync(c => c.UsuarioId == request.UsuarioId && c.TipoDeGastoId == request.TipoDeGastoId && c.Id != id);
        if (duplicado)
        {
            return (null, "Ese usuario ya tiene asignado ese tipo de gasto.");
        }

        registro.UsuarioId = request.UsuarioId;
        registro.TipoDeGastoId = request.TipoDeGastoId;
        registro.ProyectoId = request.ProyectoId;
        registro.Monto = request.Monto;

        await _dbContext.SaveChangesAsync();
        await _dbContext.Entry(registro).Reference(c => c.Usuario).LoadAsync();
        await _dbContext.Entry(registro).Reference(c => c.TipoDeGasto).LoadAsync();

        return (new CatalogoGastoTrabajadorResponse
        {
            Id = registro.Id,
            UsuarioId = registro.UsuarioId,
            Usuario = registro.Usuario.NombreCompleto,
            TipoDeGastoId = registro.TipoDeGastoId,
            TipoDeGasto = registro.TipoDeGasto.Nombre,
            ProyectoId = registro.ProyectoId,
            Proyecto = proyecto.Nombre,
            Monto = registro.Monto,
            FechaCreacion = registro.FechaCreacion
        }, null);
    }

    /// <summary>
    /// Elimina físicamente un registro del catálogo de gasto por trabajador.
    /// Esta entidad no maneja un flag Activo (no tiene sentido "desactivar"
    /// una asignación de gasto fijo), así que la única acción posible además
    /// de editar es eliminarlo directamente de la base de datos.
    /// </summary>
    public async Task<(bool exito, string? error)> EliminarCatalogoGastoTrabajadorAsync(int id)
    {
        var registro = await _dbContext.CatalogoGastoTrabajador.FindAsync(id);
        if (registro is null)
        {
            return (false, "El registro no existe o ya fue eliminado.");
        }

        _dbContext.CatalogoGastoTrabajador.Remove(registro);
        await _dbContext.SaveChangesAsync();
        return (true, null);
    }

// ===== Centros de Costo =====

    public async Task<IReadOnlyList<CentroCostoResponse>> ListarCentrosCostoAsync(int? marcaId)
    {
        var query = _dbContext.CentrosCosto.Where(c => c.Activo);

        if (marcaId.HasValue)
        {
            query = query.Where(c => c.MarcaId == marcaId.Value);
        }

        return await query
            .OrderBy(c => c.Nombre)
            .Select(c => new CentroCostoResponse
            {
                Id = c.Id,
                Nombre = c.Nombre,
                Codigo = c.Codigo,
                MarcaId = c.MarcaId,
                ProyectoId = c.ProyectoId,
                PresupuestoTotal = c.PresupuestoTotal,
                TipoCiclo = c.TipoCiclo,
                Activo = c.Activo
            })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<CentroCostoResponse>> ListarCentrosCostoAdminAsync(int? marcaId)
    {
        var query = _dbContext.CentrosCosto
            .Include(c => c.Marca)
            .Include(c => c.Proyecto)
            .Include(c => c.ResponsableUsuario)
            .AsQueryable();

        if (marcaId.HasValue)
        {
            query = query.Where(c => c.MarcaId == marcaId.Value);
        }

        var centros = await query
            .OrderBy(c => c.Nombre)
            .ToListAsync();

        var centroIds = centros.Select(c => c.Id).ToList();

        var asignados = await _dbContext.Usuarios
            .Where(u => u.CentroCostoId != null && centroIds.Contains(u.CentroCostoId!.Value) && u.Activo)
            .Select(u => new { u.CentroCostoId, u.Id, u.NombreCompleto, u.CuotaIndividual })
            .ToListAsync();

        return centros.Select(c => new CentroCostoResponse
        {
            Id = c.Id,
            Nombre = c.Nombre,
            Codigo = c.Codigo,
            MarcaId = c.MarcaId,
            Marca = c.Marca.Nombre,
            MarcaLogoUrl = c.Marca.LogoUrl,
            ProyectoId = c.ProyectoId,
            Proyecto = c.Proyecto?.Nombre,
            PresupuestoTotal = c.PresupuestoTotal,
            TipoCiclo = c.TipoCiclo,
            FechaInicioCiclo = c.FechaInicioCiclo,
            FechaFinCiclo = c.FechaFinCiclo,
            ResponsableUsuarioId = c.ResponsableUsuarioId,
            ResponsableUsuario = c.ResponsableUsuario?.NombreCompleto,
            Activo = c.Activo,
            FechaCreacion = c.FechaCreacion,
            UsuariosAsignados = asignados
                .Where(a => a.CentroCostoId == c.Id)
                .Select(a => new UsuarioAsignadoResponse
                {
                    UsuarioId = a.Id,
                    Usuario = a.NombreCompleto,
                    CuotaIndividual = a.CuotaIndividual ?? 0
                })
                .ToList()
        }).ToList();
    }

    public async Task<(CentroCostoResponse? centroCosto, string? error)> CrearCentroCostoAsync(CrearCentroCostoRequest request)
    {
        var validacion = await ValidarCentroCostoRequestAsync(
            request.MarcaId, request.ProyectoId, request.ResponsableUsuarioId,
            request.TipoCiclo, request.FechaInicioCiclo, request.FechaFinCiclo,
            request.PresupuestoTotal, request.UsuariosAsignados, centroCostoIdExcluir: null);

        if (validacion is not null)
        {
            return (null, validacion);
        }

        var duplicado = await _dbContext.CentrosCosto.AnyAsync(c => c.Nombre == request.Nombre && c.MarcaId == request.MarcaId);
        if (duplicado)
        {
            return (null, "No se puede insertar el mismo centro de costo y marca, favor de verificar o contactar al Administrador");
        }

        var centroCosto = new CentroCosto
        {
            Nombre = request.Nombre,
            Codigo = string.IsNullOrWhiteSpace(request.Codigo) ? null : request.Codigo,
            MarcaId = request.MarcaId,
            ProyectoId = request.ProyectoId,
            PresupuestoTotal = request.PresupuestoTotal,
            TipoCiclo = request.TipoCiclo,
            FechaInicioCiclo = request.FechaInicioCiclo,
            FechaFinCiclo = request.FechaFinCiclo,
            ResponsableUsuarioId = request.ResponsableUsuarioId,
            Activo = true,
            FechaCreacion = FechaMexico.Ahora()
        };

        _dbContext.CentrosCosto.Add(centroCosto);
        await _dbContext.SaveChangesAsync();

        // Asignar usuarios con su cuota individual
        var usuarios = await _dbContext.Usuarios
            .Where(u => request.UsuariosAsignados.Select(a => a.UsuarioId).Contains(u.Id))
            .ToListAsync();

        foreach (var asignacion in request.UsuariosAsignados)
        {
            var usuario = usuarios.First(u => u.Id == asignacion.UsuarioId);
            usuario.CentroCostoId = centroCosto.Id;
            usuario.CuotaIndividual = asignacion.CuotaIndividual;
        }

        await _dbContext.SaveChangesAsync();
        await _dbContext.Entry(centroCosto).Reference(c => c.Marca).LoadAsync();
        if (centroCosto.ProyectoId.HasValue)
        {
            await _dbContext.Entry(centroCosto).Reference(c => c.Proyecto).LoadAsync();
        }
        if (centroCosto.ResponsableUsuarioId.HasValue)
        {
            await _dbContext.Entry(centroCosto).Reference(c => c.ResponsableUsuario).LoadAsync();
        }

        return (await ObtenerCentroCostoResponseAsync(centroCosto.Id), null);
    }

    public async Task<(CentroCostoResponse? centroCosto, string? error)> ActualizarCentroCostoAsync(int id, ActualizarCentroCostoRequest request)
    {
        var centroCosto = await _dbContext.CentrosCosto.FindAsync(id);
        if (centroCosto is null)
        {
            return (null, "Centro de costo no encontrado.");
        }

        var validacion = await ValidarCentroCostoRequestAsync(
            request.MarcaId, request.ProyectoId, request.ResponsableUsuarioId,
            request.TipoCiclo, request.FechaInicioCiclo, request.FechaFinCiclo,
            request.PresupuestoTotal, request.UsuariosAsignados, centroCostoIdExcluir: id);

        if (validacion is not null)
        {
            return (null, validacion);
        }

        var duplicado = await _dbContext.CentrosCosto.AnyAsync(c => c.Nombre == request.Nombre && c.MarcaId == request.MarcaId && c.Id != id);
        if (duplicado)
        {
            return (null, "No se puede insertar el mismo centro de costo y marca, favor de verificar o contactar al Administrador");
        }

        centroCosto.Nombre = request.Nombre;
        centroCosto.Codigo = string.IsNullOrWhiteSpace(request.Codigo) ? null : request.Codigo;
        centroCosto.MarcaId = request.MarcaId;
        centroCosto.ProyectoId = request.ProyectoId;
        centroCosto.PresupuestoTotal = request.PresupuestoTotal;
        centroCosto.TipoCiclo = request.TipoCiclo;
        centroCosto.FechaInicioCiclo = request.FechaInicioCiclo;
        centroCosto.FechaFinCiclo = request.FechaFinCiclo;
        centroCosto.ResponsableUsuarioId = request.ResponsableUsuarioId;

        // Libera a los usuarios que ya no vienen en la lista nueva
        var usuariosActualesIds = await _dbContext.Usuarios
            .Where(u => u.CentroCostoId == id)
            .Select(u => u.Id)
            .ToListAsync();

        var nuevosIds = request.UsuariosAsignados.Select(a => a.UsuarioId).ToList();
        var idsALiberar = usuariosActualesIds.Except(nuevosIds).ToList();

        if (idsALiberar.Count > 0)
        {
            var usuariosALiberar = await _dbContext.Usuarios.Where(u => idsALiberar.Contains(u.Id)).ToListAsync();
            foreach (var u in usuariosALiberar)
            {
                u.CentroCostoId = null;
                u.CuotaIndividual = null;
            }
        }

        var usuariosNuevos = await _dbContext.Usuarios
            .Where(u => nuevosIds.Contains(u.Id))
            .ToListAsync();

        foreach (var asignacion in request.UsuariosAsignados)
        {
            var usuario = usuariosNuevos.First(u => u.Id == asignacion.UsuarioId);
            usuario.CentroCostoId = id;
            usuario.CuotaIndividual = asignacion.CuotaIndividual;
        }

        await _dbContext.SaveChangesAsync();

        return (await ObtenerCentroCostoResponseAsync(id), null);
    }

    public async Task<(bool exito, string? error)> CambiarEstadoCentroCostoAsync(int id, bool activo)
    {
        var centroCosto = await _dbContext.CentrosCosto.FindAsync(id);
        if (centroCosto is null)
        {
            return (false, "Centro de costo no encontrado.");
        }

        if (!activo)
        {
            var tieneUsuariosActivos = await _dbContext.Usuarios.AnyAsync(u => u.CentroCostoId == id && u.Activo);
            if (tieneUsuariosActivos)
            {
                return (false, "No se puede desactivar: existen usuarios activos asignados a este centro de costo");
            }
        }

        centroCosto.Activo = activo;
        await _dbContext.SaveChangesAsync();
        return (true, null);
    }

    // ----- Helpers privados de Centro de Costo -----

    private async Task<string?> ValidarCentroCostoRequestAsync(
        int marcaId, int? proyectoId, int? responsableUsuarioId,
        string tipoCiclo, DateOnly? fechaInicio, DateOnly? fechaFin,
        decimal presupuestoTotal, List<UsuarioAsignadoRequest> usuariosAsignados,
        int? centroCostoIdExcluir)
    {
        var marcaExiste = await _dbContext.Marcas.AnyAsync(m => m.Id == marcaId);
        if (!marcaExiste)
        {
            return "La marca seleccionada no existe.";
        }

        if (proyectoId.HasValue)
        {
            var proyectoExiste = await _dbContext.Proyectos.AnyAsync(p => p.Id == proyectoId.Value && p.MarcaId == marcaId);
            if (!proyectoExiste)
            {
                return "El proyecto seleccionado no existe o no pertenece a la marca indicada.";
            }
        }

        if (responsableUsuarioId.HasValue)
        {
            var responsableExiste = await _dbContext.Usuarios.AnyAsync(u => u.Id == responsableUsuarioId.Value);
            if (!responsableExiste)
            {
                return "El responsable seleccionado no existe.";
            }
        }

        if (tipoCiclo != "RecurrenteMensual" && tipoCiclo != "UnicoUso")
        {
            return "El tipo de ciclo debe ser RecurrenteMensual o UnicoUso.";
        }

        if (tipoCiclo == "UnicoUso")
        {
            if (fechaInicio is null || fechaFin is null)
            {
                return "Para un centro de costo de Único uso, Fecha inicio y Fecha fin son obligatorias.";
            }
            if (fechaFin <= fechaInicio)
            {
                return "La Fecha fin debe ser posterior a la Fecha inicio.";
            }
        }
        else if (fechaInicio is not null || fechaFin is not null)
        {
            return "Un centro de costo Recurrente - Mensual no debe tener Fecha inicio ni Fecha fin.";
        }

        if (usuariosAsignados is null || usuariosAsignados.Count == 0)
        {
            return "Debe asignar al menos un usuario al centro de costo.";
        }

        var idsDuplicados = usuariosAsignados.GroupBy(a => a.UsuarioId).Any(g => g.Count() > 1);
        if (idsDuplicados)
        {
            return "No puedes asignar el mismo usuario más de una vez en el centro de costo.";
        }

        var idsUsuarios = usuariosAsignados.Select(a => a.UsuarioId).ToList();
        // Usuario.MarcaId ya no existe (se eliminó por ser redundante con
        // ProyectoId); se resuelve la marca de cada usuario vía su Proyecto.
        var usuariosExistentes = await _dbContext.Usuarios
            .Where(u => idsUsuarios.Contains(u.Id))
            .Select(u => new { u.Id, MarcaId = u.Proyecto.MarcaId, u.CentroCostoId })
            .ToListAsync();

        if (usuariosExistentes.Count != idsUsuarios.Count)
        {
            return "Uno o más usuarios seleccionados no existen.";
        }

        var usuarioDeOtraMarca = usuariosExistentes.Any(u => u.MarcaId != marcaId);
        if (usuarioDeOtraMarca)
        {
            return "Todos los usuarios asignados deben pertenecer a la misma marca del centro de costo.";
        }

        var usuarioYaEnOtroCentro = usuariosExistentes.Any(u => u.CentroCostoId != null && u.CentroCostoId != centroCostoIdExcluir);
        if (usuarioYaEnOtroCentro)
        {
            return "Uno o más usuarios ya pertenecen a otro centro de costo. Quítalos de ahí primero.";
        }

        var sumaCuotas = usuariosAsignados.Sum(a => a.CuotaIndividual);
        if (sumaCuotas != presupuestoTotal)
        {
            return $"La suma de las cuotas individuales (${sumaCuotas:N2}) debe ser igual al presupuesto total del centro de costo (${presupuestoTotal:N2}).";
        }

        return null;
    }

    private async Task<CentroCostoResponse?> ObtenerCentroCostoResponseAsync(int id)
    {
        var centroCosto = await _dbContext.CentrosCosto
            .Include(c => c.Marca)
            .Include(c => c.Proyecto)
            .Include(c => c.ResponsableUsuario)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (centroCosto is null)
        {
            return null;
        }

        var asignados = await _dbContext.Usuarios
            .Where(u => u.CentroCostoId == id)
            .Select(u => new UsuarioAsignadoResponse
            {
                UsuarioId = u.Id,
                Usuario = u.NombreCompleto,
                CuotaIndividual = u.CuotaIndividual ?? 0
            })
            .ToListAsync();

        return new CentroCostoResponse
        {
            Id = centroCosto.Id,
            Nombre = centroCosto.Nombre,
            Codigo = centroCosto.Codigo,
            MarcaId = centroCosto.MarcaId,
            Marca = centroCosto.Marca.Nombre,
            MarcaLogoUrl = centroCosto.Marca.LogoUrl,
            ProyectoId = centroCosto.ProyectoId,
            Proyecto = centroCosto.Proyecto?.Nombre,
            PresupuestoTotal = centroCosto.PresupuestoTotal,
            TipoCiclo = centroCosto.TipoCiclo,
            FechaInicioCiclo = centroCosto.FechaInicioCiclo,
            FechaFinCiclo = centroCosto.FechaFinCiclo,
            ResponsableUsuarioId = centroCosto.ResponsableUsuarioId,
            ResponsableUsuario = centroCosto.ResponsableUsuario?.NombreCompleto,
            Activo = centroCosto.Activo,
            FechaCreacion = centroCosto.FechaCreacion,
            UsuariosAsignados = asignados
        };
    }

    // ===== Aprobador por Marca =====
    //
    // Pantalla nueva (10 dic 2026): antes esta asignación (qué usuario es
    // Aprobador Coordinador/Ejecutivo de qué Marca) se hacía manual por SQL
    // directo contra la tabla AprobadorMarcas. La tabla solo vincula
    // Usuario+Marca; el "tipo" de aprobador (Coordinador o Ejecutivo) no se
    // guarda aquí porque ya lo define el Rol global del Usuario — guardarlo
    // también en esta tabla sería redundante (confirmado: una persona no
    // cambia de rol según la marca).

    public async Task<IReadOnlyList<AprobadorMarcaResponse>> ListarAprobadorMarcasAsync(int? marcaId)
    {
        var query = _dbContext.AprobadorMarcas
            .Include(a => a.Usuario).ThenInclude(u => u.Rol)
            .Include(a => a.Marca)
            .AsQueryable();

        if (marcaId.HasValue)
        {
            query = query.Where(a => a.MarcaId == marcaId.Value);
        }

        return await query
            .OrderBy(a => a.Marca.Nombre).ThenBy(a => a.Usuario.NombreCompleto)
            .Select(a => new AprobadorMarcaResponse
            {
                Id = a.Id,
                UsuarioId = a.UsuarioId,
                Usuario = a.Usuario.NombreCompleto,
                Rol = a.Usuario.Rol.Nombre,
                MarcaId = a.MarcaId,
                Marca = a.Marca.Nombre,
                MarcaLogoUrl = a.Marca.LogoUrl,
                FechaCreacion = a.FechaCreacion
            })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<UsuarioAprobadorCatalogo>> ListarUsuariosAprobadoresAsync()
    {
        return await _dbContext.Usuarios
            .Include(u => u.Rol)
            .Where(u => u.Activo && RolesAprobadores.Contains(u.Rol.Nombre))
            .OrderBy(u => u.NombreCompleto)
            .Select(u => new UsuarioAprobadorCatalogo
            {
                Id = u.Id,
                NombreCompleto = u.NombreCompleto,
                Rol = u.Rol.Nombre
            })
            .ToListAsync();
    }

    /// <summary>
    /// Rediseñado (14 dic 2026): asigna en una sola llamada al Coordinador
    /// y/o al Ejecutivo de una misma Marca, en vez de requerir 2 vueltas al
    /// diálogo. Si alguno de los 2 ya estaba asignado a esa marca, ese se
    /// omite silenciosamente (no se duplica ni se reporta como error) y el
    /// otro sí se crea; solo se regresa error si ninguno pudo crearse por
    /// alguna razón, o si no se mandó ningún usuario.
    /// </summary>
    public async Task<(List<AprobadorMarcaResponse> creados, string? error)> CrearAprobadorMarcaAsync(CrearAprobadorMarcaRequest request)
    {
        if (request.UsuarioCoordinadorId is null && request.UsuarioEjecutivoId is null)
        {
            return (new List<AprobadorMarcaResponse>(), "Selecciona al menos un usuario (Coordinador o Ejecutivo).");
        }

        var marca = await _dbContext.Marcas.FindAsync(request.MarcaId);
        if (marca is null)
        {
            return (new List<AprobadorMarcaResponse>(), "La marca seleccionada no existe.");
        }

        if (request.UsuarioCoordinadorId.HasValue && request.UsuarioEjecutivoId.HasValue
            && request.UsuarioCoordinadorId.Value == request.UsuarioEjecutivoId.Value)
        {
            return (new List<AprobadorMarcaResponse>(), "No puedes seleccionar al mismo usuario como Coordinador y como Ejecutivo.");
        }

        var creados = new List<AprobadorMarcaResponse>();
        var yaExistian = 0;
        var totalSolicitados = 0;

        if (request.UsuarioCoordinadorId.HasValue)
        {
            totalSolicitados++;
            var (creado, yaExistia, error) = await CrearAprobadorMarcaIndividualAsync(
                request.UsuarioCoordinadorId.Value, request.MarcaId, marca, "Aprobador Coordinador");
            if (error is not null)
            {
                return (new List<AprobadorMarcaResponse>(), error);
            }
            if (yaExistia)
            {
                yaExistian++;
            }
            else if (creado is not null)
            {
                creados.Add(creado);
            }
        }

        if (request.UsuarioEjecutivoId.HasValue)
        {
            totalSolicitados++;
            var (creado, yaExistia, error) = await CrearAprobadorMarcaIndividualAsync(
                request.UsuarioEjecutivoId.Value, request.MarcaId, marca, "Aprobador Ejecutivo");
            if (error is not null)
            {
                return (new List<AprobadorMarcaResponse>(), error);
            }
            if (yaExistia)
            {
                yaExistian++;
            }
            else if (creado is not null)
            {
                creados.Add(creado);
            }
        }

        if (creados.Count == 0 && yaExistian == totalSolicitados)
        {
            return (new List<AprobadorMarcaResponse>(), "El usuario o los usuarios seleccionados ya estaban asignados como aprobadores de esa marca.");
        }

        return (creados, null);
    }

    /// <summary>
    /// Crea una sola asignación AprobadorMarca, validando que el usuario
    /// exista y tenga exactamente el rol esperado ("Aprobador Coordinador"
    /// o "Aprobador Ejecutivo", según con qué combo vino en el diálogo). Si
    /// ya existía esa asignación, regresa yaExistia=true sin tronar, para
    /// que el otro usuario del request sí se pueda guardar.
    /// </summary>
    private async Task<(AprobadorMarcaResponse? creado, bool yaExistia, string? error)> CrearAprobadorMarcaIndividualAsync(
        int usuarioId, int marcaId, Marca marca, string rolEsperado)
    {
        var usuario = await _dbContext.Usuarios.Include(u => u.Rol).FirstOrDefaultAsync(u => u.Id == usuarioId);
        if (usuario is null)
        {
            return (null, false, $"El usuario seleccionado como {rolEsperado} no existe.");
        }

        if (usuario.Rol.Nombre != rolEsperado)
        {
            return (null, false, $"El usuario seleccionado como {rolEsperado} no tiene ese rol asignado (tiene: {usuario.Rol.Nombre}).");
        }

        var yaExiste = await _dbContext.AprobadorMarcas.AnyAsync(a => a.UsuarioId == usuarioId && a.MarcaId == marcaId);
        if (yaExiste)
        {
            return (null, true, null);
        }

        var aprobadorMarca = new AprobadorMarca
        {
            UsuarioId = usuarioId,
            MarcaId = marcaId,
            FechaCreacion = FechaMexico.Ahora()
        };

        _dbContext.AprobadorMarcas.Add(aprobadorMarca);
        await _dbContext.SaveChangesAsync();

        return (new AprobadorMarcaResponse
        {
            Id = aprobadorMarca.Id,
            UsuarioId = usuario.Id,
            Usuario = usuario.NombreCompleto,
            Rol = usuario.Rol.Nombre,
            MarcaId = marca.Id,
            Marca = marca.Nombre,
            MarcaLogoUrl = marca.LogoUrl,
            FechaCreacion = aprobadorMarca.FechaCreacion
        }, false, null);
    }

    public async Task<(bool exito, string? error)> EliminarAprobadorMarcaAsync(int id)
    {
        var aprobadorMarca = await _dbContext.AprobadorMarcas.FindAsync(id);
        if (aprobadorMarca is null)
        {
            return (false, "El registro no existe o ya fue eliminado.");
        }

        _dbContext.AprobadorMarcas.Remove(aprobadorMarca);
        await _dbContext.SaveChangesAsync();
        return (true, null);
    }
}
