using System.ComponentModel.DataAnnotations;

namespace ControlGastos.Application.DTOs;

public class OlvideContrasenaRequest
{
    [Required]
    [EmailAddress]
    public string CorreoCorporativo { get; set; } = string.Empty;
}