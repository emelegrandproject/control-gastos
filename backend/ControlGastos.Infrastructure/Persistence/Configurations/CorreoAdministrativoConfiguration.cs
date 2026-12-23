using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence.Configurations;

public class CorreoAdministrativoConfiguration : IEntityTypeConfiguration<CorreoAdministrativo>
{
    public void Configure(EntityTypeBuilder<CorreoAdministrativo> builder)
    {
        builder.ToTable("CorreosAdministrativos");

        builder.HasIndex(c => c.Correo).IsUnique();
    }
}
