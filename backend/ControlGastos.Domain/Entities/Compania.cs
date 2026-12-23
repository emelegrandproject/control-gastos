namespace ControlGastos.Domain.Entities;

public class Compania
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string NombreCorto { get; set; } = string.Empty;
    public string RFC { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public string? Actividad { get; set; }
    public string? LogoUrl { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }

    public ICollection<Marca> Marcas { get; set; } = new List<Marca>();
}
