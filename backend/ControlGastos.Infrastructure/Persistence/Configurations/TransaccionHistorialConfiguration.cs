using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence.Configurations;

public class TransaccionHistorialConfiguration : IEntityTypeConfiguration<TransaccionHistorial>
{
    public void Configure(EntityTypeBuilder<TransaccionHistorial> builder)
    {
        builder.ToTable("TransaccionHistorial");

        builder.Property(h => h.TipoEvento).HasConversion<byte>();

        // TransaccionHistorial -> Transaccion (obligatoria; se borra en
        // cascada junto con la Transacción).
        builder.HasOne(h => h.Transaccion)
            .WithMany(t => t.Historial)
            .HasForeignKey(h => h.TransaccionId)
            .OnDelete(DeleteBehavior.Cascade);

        // TransaccionHistorial -> Usuario (quién generó el evento).
        builder.HasOne(h => h.Usuario)
            .WithMany()
            .HasForeignKey(h => h.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
