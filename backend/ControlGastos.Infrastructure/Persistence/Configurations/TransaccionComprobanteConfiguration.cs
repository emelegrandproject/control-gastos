// ============================================================
// REEMPLAZA: ControlGastos.Infrastructure/Persistence/Configurations/TransaccionComprobanteConfiguration.cs
// Único cambio: se agregó HasPrecision a las 5 propiedades decimales
// (quitan los warnings Model.Validation[30000] de la consola). Todo lo
// demás queda exactamente igual a tu archivo.
//
// Nota sobre TasaIva: es una TASA (ej. 0.16 para 16%), no un monto en
// pesos, así que usa decimal(5,4) en vez de (18,2) — permite hasta
// 9.9999, de sobra para cualquier tasa de IVA real, con la precisión de
// 4 decimales que trae el XML del CFDI.
// ============================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence.Configurations;

public class TransaccionComprobanteConfiguration : IEntityTypeConfiguration<TransaccionComprobante>
{
    public void Configure(EntityTypeBuilder<TransaccionComprobante> builder)
    {
        builder.ToTable("TransaccionComprobantes");

        builder.Property(c => c.TipoComprobante).HasConversion<byte>();

        // Precisión explícita (eran warnings de Model.Validation[30000]).
        builder.Property(c => c.Subtotal).HasPrecision(18, 2);
        builder.Property(c => c.Total).HasPrecision(18, 2);
        builder.Property(c => c.TotalImpuestosTrasladados).HasPrecision(18, 2);
        builder.Property(c => c.ImporteIva).HasPrecision(18, 2);
        builder.Property(c => c.TasaIva).HasPrecision(5, 4);

        // Uuid único solo cuando no es NULL (coincide con el índice
        // filtrado creado en SQL en el script 05).
        builder.HasIndex(c => c.Uuid).IsUnique().HasFilter("[Uuid] IS NOT NULL");

        // TransaccionComprobante -> Transaccion (obligatoria; se borran en
        // cascada junto con la Transacción).
        builder.HasOne(c => c.Transaccion)
            .WithMany(t => t.Comprobantes)
            .HasForeignKey(c => c.TransaccionId)
            .OnDelete(DeleteBehavior.Cascade);

        // TransaccionComprobante -> TipoDeGasto (opcional: NULL mientras
        // está PendienteCatalogoSat).
        builder.HasOne(c => c.TipoGasto)
            .WithMany()
            .HasForeignKey(c => c.TipoGastoId)
            .OnDelete(DeleteBehavior.Restrict);

        // TransaccionComprobante -> CatalogoProductoSAT (opcional, misma razón).
        builder.HasOne(c => c.CatalogoProductoSat)
            .WithMany()
            .HasForeignKey(c => c.CatalogoProductosSatId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
