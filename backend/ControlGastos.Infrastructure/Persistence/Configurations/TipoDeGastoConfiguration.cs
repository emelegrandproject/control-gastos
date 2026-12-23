using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence.Configurations;

public class TipoDeGastoConfiguration : IEntityTypeConfiguration<TipoDeGasto>
{
    public void Configure(EntityTypeBuilder<TipoDeGasto> builder)
    {
        builder.HasIndex(t => t.Nombre).IsUnique();
    }
}