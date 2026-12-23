using ControlGastos.Application.DTOs;

namespace ControlGastos.Application.Abstractions;

public interface IUsuarioService
{
    Task<IReadOnlyList<UsuarioResponse>> ListarAsync();
    Task<UsuarioResponse?> ObtenerPorIdAsync(int id);
    Task<UsuarioDetalleResponse?> ObtenerDetalleAsync(int id);
	Task<(UsuarioResponse? Usuario, string? Error)> CrearAsync(CrearUsuarioRequest request);
    Task<(UsuarioResponse? Usuario, string? Error)> ActualizarAsync(int id, ActualizarUsuarioRequest request);
    Task<(bool Exito, string? Error)> CambiarEstadoAsync(int id, bool activo);
    Task<(bool Exito, string? Error)> IniciarReseteoAsync(int id);
	Task<(bool Exito, string? Error)> IniciarReseteoPorCorreoAsync(string correoCorporativo);
    Task<(bool Exito, string? Error)> ResetearContrasenaManualAsync(int id, string nuevaContrasena);
    Task<(bool Exito, string? Error)> ActivarCuentaAsync(ActivarCuentaRequest request);
    Task<bool> ExisteCorreoAsync(string correoCorporativo);

}