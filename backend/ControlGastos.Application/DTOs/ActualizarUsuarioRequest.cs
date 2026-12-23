// ============================================================
// REEMPLAZA el archivo existente en:
// ControlGastos.Application/DTOs/ActualizarUsuarioRequest.cs
// ============================================================
// Cambios de esta entrega (1 dic 2026): se eliminan MarcaId y
// PresupuestoMensual. Solo ProyectoId se envía; Marca se resuelve del
// lado del servidor a partir de él.
// ============================================================

using System.ComponentModel.DataAnnotations;

namespace ControlGastos.Application.DTOs;

public class ActualizarUsuarioRequest
{
    [Required]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string CorreoCorporativo { get; set; } = string.Empty;

    [Required]
    public int RolId { get; set; }

    [Required]
    public int ProyectoId { get; set; }

    [Required]
    public int BancoId { get; set; }

    [Required]
    public string NumeroCuenta { get; set; } = string.Empty;

    [Required]
    [StringLength(18, MinimumLength = 18, ErrorMessage = "La CLABE debe tener exactamente 18 dígitos.")]
    public string ClabeInterbancaria { get; set; } = string.Empty;

    [Required]
    [StringLength(16, MinimumLength = 16, ErrorMessage = "El número de tarjeta debe tener exactamente 16 dígitos.")]
    [RegularExpression(@"^\d{16}$", ErrorMessage = "El número de tarjeta debe contener solo dígitos.")]
    public string NumeroTarjeta { get; set; } = string.Empty;

    public int? JobCandidateId { get; set; }
}
