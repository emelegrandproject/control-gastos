using System.ComponentModel.DataAnnotations;

namespace ControlGastos.Application.DTOs;

public class ResetearContrasenaManualRequest
{
    [Required]
    [RegularExpression(
        @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z0-9]).{7,}$",
        ErrorMessage = "La contraseña debe tener mínimo 7 caracteres, con mayúscula, minúscula, número y carácter especial.")]
    public string NuevaContrasena { get; set; } = string.Empty;
}