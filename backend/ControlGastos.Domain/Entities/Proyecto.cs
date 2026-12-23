namespace ControlGastos.Domain.Entities;

public class Proyecto
{
    public int Id { get; set; }
    public int MarcaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Notificacion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTimeOffset FechaCreacion { get; set; }

    public Marca Marca { get; set; } = null!;
    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
    public ICollection<CatalogoGastoTrabajador> CatalogoGastoTrabajador { get; set; } = new List<CatalogoGastoTrabajador>();
}