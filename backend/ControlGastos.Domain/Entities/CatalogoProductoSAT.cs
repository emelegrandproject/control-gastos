namespace ControlGastos.Domain.Entities;

public class CatalogoProductoSAT
{
    public int Id { get; set; }
    public string ClaveProductoServicio { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int TipoDeGastoId { get; set; }
    public bool Activo { get; set; } = true;

    public TipoDeGasto TipoDeGasto { get; set; } = null!;
}
