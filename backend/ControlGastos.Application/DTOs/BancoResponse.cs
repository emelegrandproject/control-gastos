namespace ControlGastos.Application.DTOs;

public class BancoResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
}
