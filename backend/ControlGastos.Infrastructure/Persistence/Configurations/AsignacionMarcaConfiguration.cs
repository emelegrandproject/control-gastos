using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence.Configurations;

public class AsignacionMarcaConfiguration : IEntityTypeConfiguration<AsignacionMarca>
{
    public void Configure(EntityTypeBuilder<AsignacionMarca> builder)
    {
        builder.HasIndex(a => new { a.UsuarioId, a.MarcaId }).IsUnique();
    }
}