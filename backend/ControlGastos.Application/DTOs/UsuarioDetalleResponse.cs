// ============================================================
// REEMPLAZA el archivo existente en:
// ControlGastos.Application/DTOs/UsuarioDetalleResponse.cs
// ============================================================
// Confirmado contra el archivo real (1 dic 2026): coincide campo por
// campo salvo por PresupuestoMensual, que se elimina aquí.
//
// Cambios de esta entrega:
// - Se elimina PresupuestoMensual (ya no existe en Usuario).
// - CompaniaId/Compania/MarcaId/Marca se conservan como campos
//   derivados: su valor ahora sale de u.Proyecto.Marca.* en vez de ser
//   un campo propio del usuario.
// ============================================================

namespace ControlGastos.Application.DTOs;

public class UsuarioDetalleResponse
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string CorreoCorporativo { get; set; } = string.Empty;
    public int RolId { get; set; }
    public string Rol { get; set; } = string.Empty;
    public int CompaniaId { get; set; }
    public string Compania { get; set; } = string.Empty;
    public int MarcaId { get; set; }
    public string Marca { get; set; } = string.Empty;
    public int ProyectoId { get; set; }
    public string Proyecto { get; set; } = string.Empty;
    public int BancoId { get; set; }
    public string NumeroCuenta { get; set; } = string.Empty;
    public string ClabeInterbancaria { get; set; } = string.Empty;
    public string? NumeroTarjeta { get; set; }
    public bool Activo { get; set; }
    public int? JobCandidateId { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
}
