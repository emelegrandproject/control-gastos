using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence.Configurations;

public class AprobadorMarcaConfiguration : IEntityTypeConfiguration<AprobadorMarca>
{
    public void Configure(EntityTypeBuilder<AprobadorMarca> builder)
    {
        builder.ToTable("AprobadorMarcas");

        // Un mismo aprobador no puede repetirse dos veces en la misma marca
        // (coincide con el índice único creado en SQL en el script 08).
        builder.HasIndex(a => new { a.UsuarioId, a.MarcaId }).IsUnique();

        // AprobadorMarca -> Usuario (declarado explícito: Usuario no tiene
        // una colección de vuelta hacia AprobadorMarca, así que usamos
        // WithMany() sin navegación inversa, igual que en CentroCostoConfiguration).
        builder.HasOne(a => a.Usuario)
            .WithMany()
            .HasForeignKey(a => a.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Marca)
            .WithMany()
            .HasForeignKey(a => a.MarcaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
