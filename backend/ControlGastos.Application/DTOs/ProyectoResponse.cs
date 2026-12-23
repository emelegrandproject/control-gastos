namespace ControlGastos.Application.DTOs;

public class ProyectoResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Notificacion { get; set; }
    public int MarcaId { get; set; }
    public string Marca { get; set; } = string.Empty;
    public string? MarcaLogoUrl { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
}
