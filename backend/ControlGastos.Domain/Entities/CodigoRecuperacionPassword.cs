namespace ControlGastos.Domain.Entities;

public class CodigoRecuperacionPassword
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public DateTimeOffset FechaExpiracion { get; set; }
    public bool Usado { get; set; }
    public DateTimeOffset? FechaUso { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }

    public Usuario Usuario { get; set; } = null!;
}