// ============================================================
// REEMPLAZA el archivo existente en:
// ControlGastos.Domain/Entities/Usuario.cs
// ============================================================
// Cambios de esta entrega (1 dic 2026):
// - Se eliminan CompaniaId/Compania y MarcaId/Marca: eran redundantes,
//   porque ya se pueden resolver siempre a través de ProyectoId ->
//   Proyecto.Marca -> Proyecto.Marca.Compania.
// - Se elimina PresupuestoMensual: ya no se usa, el presupuesto real
//   del usuario viene de CentroCostoId + CuotaIndividual.
// ============================================================

namespace ControlGastos.Domain.Entities;

public class Usuario
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string CorreoCorporativo { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public int RolId { get; set; }
    public int ProyectoId { get; set; }
    public int? CentroCostoId { get; set; }
    public CentroCosto? CentroCosto { get; set; }
    public decimal? CuotaIndividual { get; set; }
    public int BancoId { get; set; }
    public string NumeroCuenta { get; set; } = string.Empty;
    public string ClabeInterbancaria { get; set; } = string.Empty;
    public string? NumeroTarjeta { get; set; }
    public bool Activo { get; set; } = true;

    // Para Aprobador Coordinador: cuando está en true, permite que el
    // Aprobador Ejecutivo de la misma marca apruebe directo transacciones
    // con RequiereAprobacionEjecutivo = true, sin esperar la aprobación
    // del Coordinador. Lo activa/desactiva el Administrador manualmente.
    public bool Ausente { get; set; } = false;
    public int? JobCandidateId { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }

    public Rol Rol { get; set; } = null!;
    public Proyecto Proyecto { get; set; } = null!;
    public Banco Banco { get; set; } = null!;
    public ICollection<AsignacionMarca> AsignacionesMarca { get; set; } = new List<AsignacionMarca>();
    public ICollection<CodigoRecuperacionPassword> CodigosRecuperacionPassword { get; set; } = new List<CodigoRecuperacionPassword>();
    public ICollection<CatalogoGastoTrabajador> CatalogoGastoTrabajador { get; set; } = new List<CatalogoGastoTrabajador>();
}
