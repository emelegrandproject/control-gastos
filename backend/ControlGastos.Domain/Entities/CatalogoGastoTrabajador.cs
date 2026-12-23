namespace ControlGastos.Domain.Entities;

public class CatalogoGastoTrabajador
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public int TipoDeGastoId { get; set; }
    public int ProyectoId { get; set; }
    public decimal Monto { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }

    public Usuario Usuario { get; set; } = null!;
    public TipoDeGasto TipoDeGasto { get; set; } = null!;
    // public Proyecto Proyecto { get; set; } = null!;
}