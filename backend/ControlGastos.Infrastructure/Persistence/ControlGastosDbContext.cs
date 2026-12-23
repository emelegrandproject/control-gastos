using Microsoft.EntityFrameworkCore;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence;

public class ControlGastosDbContext : DbContext
{
    public ControlGastosDbContext(DbContextOptions<ControlGastosDbContext> options)
        : base(options)
    {
    }

    public DbSet<Compania> Companias { get; set; } = null!;
    public DbSet<Marca> Marcas { get; set; } = null!;
    public DbSet<Rol> Roles { get; set; } = null!;
    public DbSet<Banco> Bancos { get; set; } = null!;
    public DbSet<Proyecto> Proyectos { get; set; } = null!;
    public DbSet<TipoDeGasto> TipoDeGasto { get; set; } = null!;
    public DbSet<CatalogoProductoSAT> CatalogoProductosSAT { get; set; } = null!;
    public DbSet<Usuario> Usuarios { get; set; } = null!;
    public DbSet<AsignacionMarca> AsignacionesMarca { get; set; } = null!;
    public DbSet<CodigoRecuperacionPassword> CodigosRecuperacionPassword { get; set; } = null!;
    public DbSet<CatalogoGastoTrabajador> CatalogoGastoTrabajador { get; set; } = null!;
    public DbSet<CentroCosto> CentrosCosto => Set<CentroCosto>();

    // ===== Módulo Transacciones =====
    public DbSet<Transaccion> Transacciones => Set<Transaccion>();
    public DbSet<TransaccionComprobante> TransaccionComprobantes => Set<TransaccionComprobante>();
    public DbSet<TransaccionHistorial> TransaccionHistorial => Set<TransaccionHistorial>();
    public DbSet<CorreoAdministrativo> CorreosAdministrativos => Set<CorreoAdministrativo>();
    public DbSet<AprobadorMarca> AprobadorMarcas => Set<AprobadorMarca>();

    // Pendiente de implementar el job de 3 días (Caso 05, acordado 18 nov
    // 2026): se agrega el DbSet desde ahora porque la entidad ya existe en
    // Transaccion.cs, pero la lógica completa del job/disparo manual del
    // Administrador queda pendiente a propósito hasta terminar las pruebas
    // (instrucción del usuario, 19 nov 2026).
    public DbSet<TransaccionDescuento> TransaccionDescuentos => Set<TransaccionDescuento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ControlGastosDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
