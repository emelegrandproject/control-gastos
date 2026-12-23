namespace ControlGastos.Domain.Entities;

public class Marca
{
    public int Id { get; set; }
    public int CompaniaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string NombreCorto { get; set; } = string.Empty;
    public string RFC { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public DateTimeOffset FechaCreacion { get; set; }
    public bool RequiereSegundaAprobacion { get; set; }
    public string? LogoUrl { get; set; }

    public Compania Compania { get; set; } = null!;
    public ICollection<Proyecto> Proyectos { get; set; } = new List<Proyecto>();
    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
    public ICollection<AsignacionMarca> AsignacionesMarca { get; set; } = new List<AsignacionMarca>();
}
