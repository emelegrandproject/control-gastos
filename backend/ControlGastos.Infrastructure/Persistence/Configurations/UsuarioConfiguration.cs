// ============================================================
// REEMPLAZA: ControlGastos.Infrastructure/Persistence/Configurations/UsuarioConfiguration.cs
// ============================================================
// Cambio de esta entrega (1 dic 2026): se quita la línea de
// PresupuestoMensual (el campo ya no existe en Usuario). CuotaIndividual
// conserva su HasPrecision(18, 2). Todo lo demás queda igual.
// ============================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        // El correo corporativo debe ser único en toda la tabla
        builder.HasIndex(u => u.CorreoCorporativo).IsUnique();

        // Precisión explícita (eran warnings de Model.Validation[30000]).
        builder.Property(u => u.CuotaIndividual).HasPrecision(18, 2);

        // NOTA: Se eliminó HasAlternateKey.
        // La clave primaria sigue siendo solo 'Id' (por convención de EF Core).
        // Esto permite que ProyectoId se pueda actualizar libremente.

        //        // Usuario -> CentroCosto (declarado explícito por la misma
        //        // razón de ambigüedad mencionada arriba en CentroCostoConfiguration)
        builder.HasOne(u => u.CentroCosto)
            .WithMany()
            .HasForeignKey(u => u.CentroCostoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
