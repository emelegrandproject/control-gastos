// ============================================================
// REEMPLAZA: ControlGastos.Infrastructure/Persistence/Configurations/CentroCostoConfiguration.cs
// Único cambio: se agregó HasPrecision(18, 2) a PresupuestoTotal (quita
// el warning Model.Validation[30000] de la consola). Todo lo demás
// queda exactamente igual a tu archivo.
// ============================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence.Configurations;

public class CentroCostoConfiguration : IEntityTypeConfiguration<CentroCosto>
{
    public void Configure(EntityTypeBuilder<CentroCosto> builder)
    {
        builder.ToTable("CentrosCosto");

        // Precisión explícita (era warning de Model.Validation[30000]).
        builder.Property(c => c.PresupuestoTotal).HasPrecision(18, 2);

        // Código único solo cuando no es NULL (coincide con el índice
        // filtrado creado en SQL: UQ_CentrosCosto_Codigo_Filtrado)
        builder.HasIndex(c => c.Codigo).IsUnique().HasFilter("[Codigo] IS NOT NULL");

        // Nombre único por marca (coincide con UQ_CentrosCosto_Nombre_MarcaId)
        builder.HasIndex(c => new { c.Nombre, c.MarcaId }).IsUnique();

        // CentroCosto -> Marca (obligatoria)
        builder.HasOne(c => c.Marca)
            .WithMany()
            .HasForeignKey(c => c.MarcaId)
            .OnDelete(DeleteBehavior.Restrict);

        // CentroCosto -> Proyecto (opcional)
        builder.HasOne(c => c.Proyecto)
            .WithMany()
            .HasForeignKey(c => c.ProyectoId)
            .OnDelete(DeleteBehavior.Restrict);

        // CentroCosto -> Usuario (responsable, opcional).
        // Se declara explícito porque Usuario también tiene FK hacia
        // CentroCosto (CentroCostoId) y así evitamos que EF Core
        // confunda las dos relaciones Usuario<->CentroCosto.
        builder.HasOne(c => c.ResponsableUsuario)
            .WithMany()
            .HasForeignKey(c => c.ResponsableUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
