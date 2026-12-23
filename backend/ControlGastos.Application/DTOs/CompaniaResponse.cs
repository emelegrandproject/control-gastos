namespace ControlGastos.Application.DTOs;

public class CompaniaResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string NombreCorto { get; set; } = string.Empty;
    public string RFC { get; set; } = string.Empty;
    public string? Actividad { get; set; }
    public string? LogoUrl { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
}
