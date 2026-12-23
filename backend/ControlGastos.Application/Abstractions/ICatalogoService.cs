using ControlGastos.Application.DTOs;

namespace ControlGastos.Application.Abstractions;

public interface ICatalogoService
{
    // Compañías
    Task<IReadOnlyList<CompaniaResponse>> ListarCompaniasAsync();
    Task<IReadOnlyList<CompaniaResponse>> ListarCompaniasAdminAsync();
    Task<(CompaniaResponse? compania, string? error)> CrearCompaniaAsync(CrearCompaniaRequest request);
    Task<(CompaniaResponse? compania, string? error)> ActualizarCompaniaAsync(int id, ActualizarCompaniaRequest request);
    Task<(bool exito, string? error)> CambiarEstadoCompaniaAsync(int id, bool activo);
    Task<(CompaniaResponse? compania, string? logoUrlAnterior, string? error)> AsignarLogoCompaniaAsync(int id, AsignarLogoCompaniaRequest request);

    // Marcas
    Task<IReadOnlyList<MarcaResponse>> ListarMarcasAsync(int? companiaId);
    Task<IReadOnlyList<MarcaResponse>> ListarMarcasAdminAsync(int? companiaId);
    Task<(MarcaResponse? marca, string? error)> CrearMarcaAsync(CrearMarcaRequest request);
    Task<(MarcaResponse? marca, string? error)> ActualizarMarcaAsync(int id, ActualizarMarcaRequest request);
    Task<(bool exito, string? error)> CambiarEstadoMarcaAsync(int id, bool activo);
    Task<(MarcaResponse? marca, string? logoUrlAnterior, string? error)> AsignarLogoMarcaAsync(int id, AsignarLogoMarcaRequest request);

    // Proyectos
    Task<IReadOnlyList<ProyectoResponse>> ListarProyectosAsync(int? marcaId);
    Task<IReadOnlyList<ProyectoResponse>> ListarProyectosAdminAsync(int? marcaId);
    Task<(ProyectoResponse? proyecto, string? error)> CrearProyectoAsync(CrearProyectoRequest request);
    Task<(ProyectoResponse? proyecto, string? error)> ActualizarProyectoAsync(int id, ActualizarProyectoRequest request);
    Task<(bool exito, string? error)> CambiarEstadoProyectoAsync(int id, bool activo);

    // Roles
    Task<IReadOnlyList<RolResponse>> ListarRolesAsync();
    Task<IReadOnlyList<RolResponse>> ListarRolesAdminAsync();
    Task<(RolResponse? rol, string? error)> CrearRolAsync(CrearRolRequest request);
    Task<(RolResponse? rol, string? error)> ActualizarRolAsync(int id, ActualizarRolRequest request);
    Task<(bool exito, string? error)> CambiarEstadoRolAsync(int id, bool activo);

    // Bancos
    Task<IReadOnlyList<BancoResponse>> ListarBancosAsync();
    Task<IReadOnlyList<BancoResponse>> ListarBancosAdminAsync();
    Task<(BancoResponse? banco, string? error)> CrearBancoAsync(CrearBancoRequest request);
    Task<(BancoResponse? banco, string? error)> ActualizarBancoAsync(int id, ActualizarBancoRequest request);
    Task<(bool exito, string? error)> CambiarEstadoBancoAsync(int id, bool activo);
    Task<(BancoResponse? banco, string? logoUrlAnterior, string? error)> AsignarLogoBancoAsync(int id, AsignarLogoBancoRequest request);

    // Tipos de gasto
    Task<IReadOnlyList<TipoDeGastoResponse>> ListarTiposDeGastoAsync();
    Task<IReadOnlyList<TipoDeGastoResponse>> ListarTiposDeGastoAdminAsync();
    Task<(TipoDeGastoResponse? tipoDeGasto, string? error)> CrearTipoDeGastoAsync(CrearTipoDeGastoRequest request);
    Task<(TipoDeGastoResponse? tipoDeGasto, string? error)> ActualizarTipoDeGastoAsync(int id, ActualizarTipoDeGastoRequest request);
    Task<(bool exito, string? error)> CambiarEstadoTipoDeGastoAsync(int id, bool activo);

    // Catálogo de productos SAT
    Task<IReadOnlyList<CatalogoProductoSATResponse>> ListarCatalogoProductosSATAdminAsync(int? tipoDeGastoId);
    Task<(CatalogoProductoSATResponse? producto, string? error)> CrearCatalogoProductoSATAsync(CrearCatalogoProductoSATRequest request);
    Task<(CatalogoProductoSATResponse? producto, string? error)> ActualizarCatalogoProductoSATAsync(int id, ActualizarCatalogoProductoSATRequest request);
    Task<(bool exito, string? error)> CambiarEstadoCatalogoProductoSATAsync(int id, bool activo);

    // Catálogo de gasto por trabajador
    Task<IReadOnlyList<CatalogoGastoTrabajadorResponse>> ListarCatalogoGastoTrabajadorAsync();
    Task<(CatalogoGastoTrabajadorResponse? registro, string? error)> CrearCatalogoGastoTrabajadorAsync(CrearCatalogoGastoTrabajadorRequest request);
    Task<(CatalogoGastoTrabajadorResponse? registro, string? error)> ActualizarCatalogoGastoTrabajadorAsync(int id, ActualizarCatalogoGastoTrabajadorRequest request);
    Task<(bool exito, string? error)> EliminarCatalogoGastoTrabajadorAsync(int id);

    // Centros de Costo
    Task<IReadOnlyList<CentroCostoResponse>> ListarCentrosCostoAsync(int? marcaId);
    Task<IReadOnlyList<CentroCostoResponse>> ListarCentrosCostoAdminAsync(int? marcaId);
    Task<(CentroCostoResponse? centroCosto, string? error)> CrearCentroCostoAsync(CrearCentroCostoRequest request);
    Task<(CentroCostoResponse? centroCosto, string? error)> ActualizarCentroCostoAsync(int id, ActualizarCentroCostoRequest request);
    Task<(bool exito, string? error)> CambiarEstadoCentroCostoAsync(int id, bool activo);

    // Aprobador por Marca (asignar qué usuarios son Aprobador Coordinador/
    // Ejecutivo de cada Marca; antes se hacía manual por SQL directo).
    Task<IReadOnlyList<AprobadorMarcaResponse>> ListarAprobadorMarcasAsync(int? marcaId);
    Task<IReadOnlyList<UsuarioAprobadorCatalogo>> ListarUsuariosAprobadoresAsync();
    Task<(List<AprobadorMarcaResponse> creados, string? error)> CrearAprobadorMarcaAsync(CrearAprobadorMarcaRequest request);
    Task<(bool exito, string? error)> EliminarAprobadorMarcaAsync(int id);
}
