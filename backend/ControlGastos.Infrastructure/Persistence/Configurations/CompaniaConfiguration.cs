using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence.Configurations;

public class CompaniaConfiguration : IEntityTypeConfiguration<Compania>
{
    public void Configure(EntityTypeBuilder<Compania> builder)
    {
        builder.HasIndex(c => c.RFC).IsUnique();
    }
}