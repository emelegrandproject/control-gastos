// ============================================================
// REEMPLAZA: ControlGastos.Infrastructure/Persistence/Configurations/TransaccionConfiguration.cs
// Único cambio: se agregó HasPrecision(18, 2) a las 6 propiedades
// decimales (quitan los warnings Model.Validation[30000] de la
// consola). Todo lo demás queda exactamente igual a tu archivo.
// ============================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence.Configurations;

public class TransaccionConfiguration : IEntityTypeConfiguration<Transaccion>
{
    public void Configure(EntityTypeBuilder<Transaccion> builder)
    {
        builder.ToTable("Transacciones");

        builder.Property(t => t.TipoTransaccion).HasConversion<byte>();
        builder.Property(t => t.Estado).HasConversion<byte>();
        builder.Property(t => t.TipoDiferenciaComprobacion).HasConversion<byte?>();

        // Precisión explícita para que EF Core no trunque valores en
        // silencio (eran warnings de Model.Validation[30000] en consola).
        // decimal(18,2): hasta 16 dígitos enteros + 2 decimales, suficiente
        // para montos en pesos.
        builder.Property(t => t.MontoSolicitado).HasPrecision(18, 2);
        builder.Property(t => t.MontoAprobado).HasPrecision(18, 2);
        builder.Property(t => t.MontoDepositado).HasPrecision(18, 2);
        builder.Property(t => t.MontoComprobado).HasPrecision(18, 2);
        builder.Property(t => t.MontoDiferencia).HasPrecision(18, 2);
        builder.Property(t => t.MontoExcedente).HasPrecision(18, 2);

        // Transaccion -> Usuario (solicitante, obligatoria)
        builder.HasOne(t => t.Usuario)
            .WithMany()
            .HasForeignKey(t => t.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        // Transaccion -> CentroCosto (obligatoria)
        builder.HasOne(t => t.CentroCosto)
            .WithMany()
            .HasForeignKey(t => t.CentroCostoId)
            .OnDelete(DeleteBehavior.Restrict);

        // Transaccion -> TransaccionOrigen (autorreferencia, opcional)
        builder.HasOne(t => t.TransaccionOrigen)
            .WithMany()
            .HasForeignKey(t => t.TransaccionOrigenId)
            .OnDelete(DeleteBehavior.Restrict);

        // Las siguientes se declaran explícitas porque todas apuntan a
        // Usuario y EF Core no puede inferir cuál FK va con cuál navegación.
        builder.HasOne(t => t.AprobadoPorCoordinador)
            .WithMany()
            .HasForeignKey(t => t.AprobadoPorCoordinadorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.AprobadoPorEjecutivo)
            .WithMany()
            .HasForeignKey(t => t.AprobadoPorEjecutivoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.RechazadoPor)
            .WithMany()
            .HasForeignKey(t => t.RechazadoPorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
