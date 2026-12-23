// ============================================================
// REEMPLAZA: ControlGastos.Infrastructure/Persistence/Configurations/CatalogoGastoTrabajadorConfiguration.cs
// Único cambio: se agregó HasPrecision(18, 2) a Monto (quita el warning
// Model.Validation[30000] de la consola). Todo lo demás queda
// exactamente igual a tu archivo.
// ============================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ControlGastos.Domain.Entities;

namespace ControlGastos.Infrastructure.Persistence.Configurations;

public class CatalogoGastoTrabajadorConfiguration : IEntityTypeConfiguration<CatalogoGastoTrabajador>
{
    public void Configure(EntityTypeBuilder<CatalogoGastoTrabajador> builder)
    {
        // Precisión explícita (era warning de Model.Validation[30000]).
        builder.Property(c => c.Monto).HasPrecision(18, 2);

        // Un usuario no puede tener el mismo tipo de gasto asignado dos veces.
        builder.HasIndex(c => new { c.UsuarioId, c.TipoDeGastoId }).IsUnique();

        // Antes era una llave foránea compuesta (UsuarioId, ProyectoId) contra
        // Usuarios(Id, ProyectoId), para que SQL Server garantizara que el
        // ProyectoId del catálogo coincidiera con el del usuario. Se quitó
        // porque eso impedía editar el Proyecto de un usuario ya existente
        // (obligaba a ProyectoId a ser parte de la llave de Usuario).
        // Ahora es una relación simple por UsuarioId. Si en algún momento
        // necesitas que el ProyectoId del catálogo siga coincidiendo con el
        // del usuario, esa validación hay que hacerla en el código, no aquí.
        builder.HasOne(c => c.Usuario)
            .WithMany(u => u.CatalogoGastoTrabajador)
            .HasForeignKey(c => c.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
