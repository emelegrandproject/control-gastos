// ============================================================
// NUEVO ARCHIVO: ControlGastos.Application/DTOs/AprobadorMarcaRequests.cs
// ============================================================
// DTOs para la nueva pantalla de administración de AprobadorMarcas
// (asignar qué usuarios son Aprobador Coordinador/Ejecutivo de cada
// Marca). Antes esto se hacía manual por SQL directo a la tabla
// AprobadorMarcas; esta pantalla lo vuelve un catálogo más.
//
// La tabla AprobadorMarcas solo vincula Usuario+Marca (sin un campo
// de "tipo de aprobador"): el Rol del usuario (Aprobador Coordinador
// o Aprobador Ejecutivo) ya define ese tipo de forma global, así que
// agregar un campo adicional sería redundante (confirmado con el
// usuario: una persona siempre tiene el mismo rol sin importar la
// marca). El campo "rol" en el response es solo informativo, tomado
// del Usuario.Rol.Nombre.
// ============================================================

namespace ControlGastos.Application.DTOs;

public class AprobadorMarcaResponse
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public int MarcaId { get; set; }
    public string Marca { get; set; } = string.Empty;
    public string? MarcaLogoUrl { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
}

/// <summary>
/// Request rediseñado (14 dic 2026) para asignar de una sola vez al
/// Aprobador Coordinador y al Aprobador Ejecutivo de una misma Marca,
/// en vez de abrir el diálogo dos veces. Ambos usuarios son opcionales
/// (puedes mandar solo uno si todavía no tienes al otro); al menos uno
/// de los dos debe venir, lo valida el servicio. Si uno de los dos ya
/// estaba asignado a esa Marca, ese no se duplica ni se reporta como
/// error — simplemente no se vuelve a crear — y el otro sí se guarda.
/// </summary>
public class CrearAprobadorMarcaRequest
{
    public int MarcaId { get; set; }
    public int? UsuarioCoordinadorId { get; set; }
    public int? UsuarioEjecutivoId { get; set; }
}

/// <summary>
/// Opción del selector de usuarios al dar de alta un AprobadorMarca:
/// solo usuarios activos cuyo Rol sea Aprobador Coordinador o
/// Aprobador Ejecutivo.
/// </summary>
public class UsuarioAprobadorCatalogo
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
}
