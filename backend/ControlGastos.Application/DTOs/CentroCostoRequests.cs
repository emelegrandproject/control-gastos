using System.ComponentModel.DataAnnotations;

namespace ControlGastos.Application.DTOs;

// ===== Centro de Costo =====

public class CentroCostoResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Codigo { get; set; }
    public int MarcaId { get; set; }
    public string Marca { get; set; } = string.Empty;
    public string? MarcaLogoUrl { get; set; }
    public int? ProyectoId { get; set; }
    public string? Proyecto { get; set; }
    public decimal PresupuestoTotal { get; set; }
    public string TipoCiclo { get; set; } = string.Empty;
    public DateOnly? FechaInicioCiclo { get; set; }
    public DateOnly? FechaFinCiclo { get; set; }
    public int? ResponsableUsuarioId { get; set; }
    public string? ResponsableUsuario { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public IReadOnlyList<UsuarioAsignadoResponse> UsuariosAsignados { get; set; } = new List<UsuarioAsignadoResponse>();
}

public class UsuarioAsignadoResponse
{
    public int UsuarioId { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public decimal CuotaIndividual { get; set; }
}

public class UsuarioAsignadoRequest
{
    [Required]
    public int UsuarioId { get; set; }

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "La cuota individual debe ser mayor a 0.")]
    public decimal CuotaIndividual { get; set; }
}

public class CrearCentroCostoRequest
{
    [Required]
    [MaxLength(200)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Codigo { get; set; }

    [Required]
    public int MarcaId { get; set; }

    public int? ProyectoId { get; set; }

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "El presupuesto total debe ser mayor a 0.")]
    public decimal PresupuestoTotal { get; set; }

    [Required]
    public string TipoCiclo { get; set; } = string.Empty; // "RecurrenteMensual" | "UnicoUso"

    public DateOnly? FechaInicioCiclo { get; set; }

    public DateOnly? FechaFinCiclo { get; set; }

    public int? ResponsableUsuarioId { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "Debe asignar al menos un usuario al centro de costo.")]
    public List<UsuarioAsignadoRequest> UsuariosAsignados { get; set; } = new();
}

public class ActualizarCentroCostoRequest
{
    [Required]
    [MaxLength(200)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Codigo { get; set; }

    [Required]
    public int MarcaId { get; set; }

    public int? ProyectoId { get; set; }

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "El presupuesto total debe ser mayor a 0.")]
    public decimal PresupuestoTotal { get; set; }

    [Required]
    public string TipoCiclo { get; set; } = string.Empty;

    public DateOnly? FechaInicioCiclo { get; set; }

    public DateOnly? FechaFinCiclo { get; set; }

    public int? ResponsableUsuarioId { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "Debe asignar al menos un usuario al centro de costo.")]
    public List<UsuarioAsignadoRequest> UsuariosAsignados { get; set; } = new();
}
