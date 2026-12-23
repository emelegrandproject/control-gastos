// ============================================================
// ARCHIVO NUEVO — crear en:
// ControlGastos.Domain/Entities/CentroCosto.cs
// (misma carpeta donde ya están Proyecto.cs, Marca.cs, etc.)
// Ajusta el namespace si tu carpeta de entidades usa otro.
// ============================================================

namespace ControlGastos.Domain.Entities;

public class CentroCosto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Codigo { get; set; }
    public int MarcaId { get; set; }
    public Marca Marca { get; set; } = null!;
    public int? ProyectoId { get; set; }
    public Proyecto? Proyecto { get; set; }
    public decimal PresupuestoTotal { get; set; }
    public string TipoCiclo { get; set; } = string.Empty; // "RecurrenteMensual" | "UnicoUso"
    public DateOnly? FechaInicioCiclo { get; set; }
    public DateOnly? FechaFinCiclo { get; set; }
    public int? ResponsableUsuarioId { get; set; }
    public Usuario? ResponsableUsuario { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
}

// ============================================================
// AJUSTE a la entidad Usuario existente (archivo:
// ControlGastos.Domain/Entities/Usuario.cs)
// Agrega estas 4 propiedades (no borres PresupuestoMensual
// todavía, solo agrega las nuevas):
// ============================================================

//    public int? CentroCostoId { get; set; }
//    public CentroCosto? CentroCosto { get; set; }
//    public decimal? CuotaIndividual { get; set; }

// ============================================================
// AJUSTE al ControlGastosDbContext (archivo:
// ControlGastos.Infrastructure/Persistence/ControlGastosDbContext.cs)
// Agrega el DbSet, junto a los demás (Companias, Marcas, Proyectos...):
// ============================================================

//    public DbSet<CentroCosto> CentrosCosto => Set<CentroCosto>();

// Y en OnModelCreating (o en una configuración separada si usan
// IEntityTypeConfiguration por entidad), mapea la tabla real:
//
//    modelBuilder.Entity<CentroCosto>(entity =>
//    {
//        entity.ToTable("CentrosCosto");
//        entity.HasOne(c => c.Marca)
//            .WithMany()
//            .HasForeignKey(c => c.MarcaId)
//            .OnDelete(DeleteBehavior.Restrict);
//        entity.HasOne(c => c.Proyecto)
//            .WithMany()
//            .HasForeignKey(c => c.ProyectoId)
//            .OnDelete(DeleteBehavior.Restrict);
//        entity.HasOne(c => c.ResponsableUsuario)
//            .WithMany()
//            .HasForeignKey(c => c.ResponsableUsuarioId)
//            .OnDelete(DeleteBehavior.Restrict);
//    });
//
//    modelBuilder.Entity<Usuario>()
//        .HasOne(u => u.CentroCosto)
//        .WithMany()
//        .HasForeignKey(u => u.CentroCostoId)
//        .OnDelete(DeleteBehavior.Restrict);
