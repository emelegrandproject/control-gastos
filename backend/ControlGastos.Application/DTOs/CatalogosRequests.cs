using System.ComponentModel.DataAnnotations;

namespace ControlGastos.Application.DTOs;

public class CrearCompaniaRequest
{
    [Required]
    [MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string NombreCorto { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^[A-Za-z&Ññ]{3,4}\d{6}[A-Za-z0-9]{3}$", ErrorMessage = "El RFC no tiene un formato válido.")]
    public string RFC { get; set; } = string.Empty;

    public string? Actividad { get; set; }
}

public class ActualizarCompaniaRequest
{
    [Required]
    [MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string NombreCorto { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^[A-Za-z&Ññ]{3,4}\d{6}[A-Za-z0-9]{3}$", ErrorMessage = "El RFC no tiene un formato válido.")]
    public string RFC { get; set; } = string.Empty;

    public string? Actividad { get; set; }
}

public class AsignarLogoCompaniaRequest
{
    [Required]
    [MaxLength(300)]
    public string LogoUrl { get; set; } = string.Empty;
}

public class CrearMarcaRequest
{
    [Required]
    [MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string NombreCorto { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^[A-Za-z&Ññ]{3,4}\d{6}[A-Za-z0-9]{3}$", ErrorMessage = "El RFC no tiene un formato válido.")]
    public string RFC { get; set; } = string.Empty;

    [Required]
    public int CompaniaId { get; set; }
}

public class ActualizarMarcaRequest
{
    [Required]
    [MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string NombreCorto { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^[A-Za-z&Ññ]{3,4}\d{6}[A-Za-z0-9]{3}$", ErrorMessage = "El RFC no tiene un formato válido.")]
    public string RFC { get; set; } = string.Empty;

    [Required]
    public int CompaniaId { get; set; }
}

public class AsignarLogoMarcaRequest
{
    [Required]
    [MaxLength(300)]
    public string LogoUrl { get; set; } = string.Empty;
}

public class CrearProyectoRequest
{
    [Required]
    [MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [EmailAddress]
    public string? Notificacion { get; set; }

    [Required]
    public int MarcaId { get; set; }
}

public class ActualizarProyectoRequest
{
    [Required]
    [MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [EmailAddress]
    public string? Notificacion { get; set; }

    [Required]
    public int MarcaId { get; set; }
}

public class CrearRolRequest
{
    [Required]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;
}

public class ActualizarRolRequest
{
    [Required]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;
}

public class CrearBancoRequest
{
    [Required]
    [MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;
}

public class ActualizarBancoRequest
{
    [Required]
    [MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;
}

public class AsignarLogoBancoRequest
{
    [Required]
    [MaxLength(300)]
    public string LogoUrl { get; set; } = string.Empty;
}

public class CrearTipoDeGastoRequest
{
    [Required]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;
}

public class ActualizarTipoDeGastoRequest
{
    [Required]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;
}

public class CrearCatalogoProductoSATRequest
{
    [Required]
    [MaxLength(20)]
    public string ClaveProductoServicio { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    public int TipoDeGastoId { get; set; }
}

public class ActualizarCatalogoProductoSATRequest
{
    [Required]
    [MaxLength(20)]
    public string ClaveProductoServicio { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    public int TipoDeGastoId { get; set; }
}

public class CrearCatalogoGastoTrabajadorRequest
{
    [Required]
    public int UsuarioId { get; set; }

    [Required]
    public int TipoDeGastoId { get; set; }

    [Required]
    public int ProyectoId { get; set; }

    [Required]
    [Range(0.01, 9999999)]
    public decimal Monto { get; set; }
}

public class ActualizarCatalogoGastoTrabajadorRequest
{
    [Required]
    public int UsuarioId { get; set; }

    [Required]
    public int TipoDeGastoId { get; set; }

    [Required]
    public int ProyectoId { get; set; }

    [Required]
    [Range(0.01, 9999999)]
    public decimal Monto { get; set; }
}
