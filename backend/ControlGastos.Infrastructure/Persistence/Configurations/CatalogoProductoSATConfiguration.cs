using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence.Configurations;

public class CatalogoProductoSATConfiguration : IEntityTypeConfiguration<CatalogoProductoSAT>
{
    public void Configure(EntityTypeBuilder<CatalogoProductoSAT> builder)
    {
        // Un mismo código SAT puede repetirse en varios Tipos de Gasto (ej. Alimentos / Alimentos con Promotores),
        // pero no dos veces para el MISMO tipo de gasto.
        builder.HasIndex(c => new { c.ClaveProductoServicio, c.TipoDeGastoId }).IsUnique();
    }
}
