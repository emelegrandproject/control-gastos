// ============================================================
// ARCHIVO NUEVO — crear en:
// ControlGastos.Infrastructure/Persistence/Configurations/TransaccionDescuentoConfiguration.cs
// (misma carpeta donde ya están TransaccionHistorialConfiguration.cs,
// TransaccionConfiguration.cs, etc. — se aplica automáticamente vía
// ApplyConfigurationsFromAssembly, no hace falta tocar OnModelCreating).
//
// NOTA: esta tabla (TransaccionDescuentos) y su configuración se agregan
// desde ahora porque la entidad TransaccionDescuento ya existe en
// Transaccion.cs, pero la lógica completa del job automático de 3 días +
// el disparo manual del Administrador queda PENDIENTE A PROPÓSITO hasta
// que termines las pruebas (instrucción del usuario, 19 nov 2026, ver
// Caso 05 de los 5 casos del 18 nov 2026). Por ahora esto solo deja la
// tabla lista para cuando se implemente esa parte.
// ============================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence.Configurations;

public class TransaccionDescuentoConfiguration : IEntityTypeConfiguration<TransaccionDescuento>
{
    public void Configure(EntityTypeBuilder<TransaccionDescuento> builder)
    {
        builder.ToTable("TransaccionDescuentos");

        builder.Property(d => d.MontoDescuento).HasColumnType("decimal(18,2)");

        // DescuentoAplicado: Si = 1, No = 0 (bool normal, mapea directo a bit en SQL Server).
        builder.Property(d => d.DescuentoAplicado).HasDefaultValue(false);

        // TransaccionDescuento -> Transaccion (obligatoria; se borra en
        // cascada junto con la Transacción, mismo patrón que TransaccionHistorial).
        builder.HasOne(d => d.Transaccion)
            .WithMany()
            .HasForeignKey(d => d.TransaccionId)
            .OnDelete(DeleteBehavior.Cascade);

        // TransaccionDescuento -> Usuario (a quién se le aplica el descuento).
        builder.HasOne(d => d.Usuario)
            .WithMany()
            .HasForeignKey(d => d.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        // TransaccionDescuento -> Usuario que reactivó (Administrador o
        // Finanzas, acordado 20 nov 2026). Opcional: null mientras
        // Reactivado = false. Se declara explícito porque ya hay otra FK
        // a Usuario en esta misma entidad (UsuarioId) y EF Core no puede
        // inferir cuál va con cuál navegación.
        builder.HasOne(d => d.ReactivadoPorUsuario)
            .WithMany()
            .HasForeignKey(d => d.ReactivadoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
