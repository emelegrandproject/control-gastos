namespace ControlGastos.Domain.Entities;

public class TipoDeGasto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public DateTimeOffset FechaCreacion { get; set; }

    public ICollection<CatalogoProductoSAT> CatalogoProductosSAT { get; set; } = new List<CatalogoProductoSAT>();
    public ICollection<CatalogoGastoTrabajador> CatalogoGastoTrabajador { get; set; } = new List<CatalogoGastoTrabajador>();
}
