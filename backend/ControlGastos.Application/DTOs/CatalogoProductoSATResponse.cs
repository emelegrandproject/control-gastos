namespace ControlGastos.Application.DTOs;

public class CatalogoProductoSATResponse
{
    public int Id { get; set; }
    public string ClaveProductoServicio { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int TipoDeGastoId { get; set; }
    public string TipoDeGasto { get; set; } = string.Empty;
    public bool Activo { get; set; }
}
