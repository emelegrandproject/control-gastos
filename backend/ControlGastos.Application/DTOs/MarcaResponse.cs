namespace ControlGastos.Application.DTOs;

public class MarcaResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string NombreCorto { get; set; } = string.Empty;
    public string RFC { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public int CompaniaId { get; set; }
    public string Compania { get; set; } = string.Empty;
    public string? CompaniaLogoUrl { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
}
