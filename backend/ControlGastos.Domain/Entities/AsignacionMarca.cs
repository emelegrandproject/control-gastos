namespace ControlGastos.Domain.Entities;

public class AsignacionMarca
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public int MarcaId { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }

    public Usuario Usuario { get; set; } = null!;
    public Marca Marca { get; set; } = null!;
}