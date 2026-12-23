namespace ControlGastos.Application.DTOs;

public class TipoDeGastoResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
}
