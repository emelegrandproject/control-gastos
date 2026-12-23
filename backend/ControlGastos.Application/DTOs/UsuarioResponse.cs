// ============================================================
// REEMPLAZA el archivo existente en:
// ControlGastos.Application/DTOs/UsuarioResponse.cs
// ============================================================
// Cambios de esta entrega (1 dic 2026):
// - Se elimina PresupuestoMensual (ya no existe en Usuario).
// - Compania/Marca/MarcaId se conservan como campos derivados (de solo
//   lectura): su valor ahora sale de u.Proyecto.Marca.* en vez de ser
//   un campo propio del usuario. No rompe el frontend actual.
// ============================================================

namespace ControlGastos.Application.DTOs;

public class UsuarioResponse
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string CorreoCorporativo { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public string Compania { get; set; } = string.Empty;
    public string Marca { get; set; } = string.Empty;
    public string Proyecto { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public int MarcaId { get; set; }
    public int? CentroCostoId { get; set; }
    public decimal? CuotaIndividual { get; set; }

}
