namespace ControlGastos.Application.DTOs;

public class CatalogoGastoTrabajadorResponse
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public int TipoDeGastoId { get; set; }
    public string TipoDeGasto { get; set; } = string.Empty;
    public int ProyectoId { get; set; }
    public string Proyecto { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
}
