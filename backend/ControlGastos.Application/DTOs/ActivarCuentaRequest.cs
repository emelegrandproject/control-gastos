using System.ComponentModel.DataAnnotations;

namespace ControlGastos.Application.DTOs;

public class ActivarCuentaRequest
{
    [Required]
    [EmailAddress]
    public string CorreoCorporativo { get; set; } = string.Empty;

    [Required]
    public string Codigo { get; set; } = string.Empty;

    [Required]
    [RegularExpression(
        @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z0-9]).{7,}$",
        ErrorMessage = "La contraseña debe tener mínimo 7 caracteres, con mayúscula, minúscula, número y carácter especial.")]
    public string NuevaContrasena { get; set; } = string.Empty;

    [Required]
    [Compare(nameof(NuevaContrasena), ErrorMessage = "Las contraseñas no coinciden.")]
    public string ConfirmarContrasena { get; set; } = string.Empty;
}