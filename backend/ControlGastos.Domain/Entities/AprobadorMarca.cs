namespace ControlGastos.Domain.Entities;

public class AprobadorMarca
{
    public int Id { get; set; }

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public int MarcaId { get; set; }
    public Marca Marca { get; set; } = null!;

    public DateTimeOffset FechaCreacion { get; set; }
}
