export interface CompaniaCatalogo {
  id: number;
  nombre: string;
}

export interface RolCatalogo {
  id: number;
  nombre: string;
}

export interface MarcaCatalogo {
  id: number;
  nombre: string;
  companiaId: number;
}

export interface ProyectoCatalogo {
  id: number;
  nombre: string;
  marcaId: number;
}

export interface BancoCatalogo {
  id: number;
  nombre: string;
  logoUrl: string | null;
}

export interface TipoDeGastoCatalogo {
  id: number;
  nombre: string;
}

// ===== Administración de catálogos =====

export interface CompaniaAdmin {
  id: number;
  nombre: string;
  nombreCorto: string;
  rfc: string;
  actividad: string | null;
  logoUrl: string | null;
  activo: boolean;
  fechaCreacion: string;
}

export interface CrearCompaniaPayload {
  nombre: string;
  nombreCorto: string;
  rfc: string;
  actividad: string | null;
}

export interface ActualizarCompaniaPayload {
  nombre: string;
  nombreCorto: string;
  rfc: string;
  actividad: string | null;
}

export interface AsignarLogoCompaniaPayload {
  logoUrl: string;
}

export interface SubirLogoCompaniaResponse {
  url: string;
}

export interface MarcaAdmin {
  id: number;
  nombre: string;
  nombreCorto: string;
  rfc: string;
  logoUrl: string | null;
  companiaId: number;
  compania: string;
  companiaLogoUrl: string | null;
  activo: boolean;
  fechaCreacion: string;
}

export interface CrearMarcaPayload {
  nombre: string;
  nombreCorto: string;
  rfc: string;
  companiaId: number;
}

export interface ActualizarMarcaPayload {
  nombre: string;
  nombreCorto: string;
  rfc: string;
  companiaId: number;
}

export interface AsignarLogoMarcaPayload {
  logoUrl: string;
}

export interface SubirLogoMarcaResponse {
  url: string;
}

export interface ProyectoAdmin {
  id: number;
  nombre: string;
  notificacion: string | null;
  marcaId: number;
  marca: string;
  marcaLogoUrl: string | null;
  activo: boolean;
  fechaCreacion: string;
}

export interface CrearProyectoPayload {
  nombre: string;
  notificacion: string | null;
  marcaId: number;
}

export interface ActualizarProyectoPayload {
  nombre: string;
  notificacion: string | null;
  marcaId: number;
}

export interface BancoAdmin {
  id: number;
  nombre: string;
  logoUrl: string | null;
  activo: boolean;
  fechaCreacion: string;
}

export interface CrearBancoPayload {
  nombre: string;
}

export interface ActualizarBancoPayload {
  nombre: string;
}

export interface AsignarLogoBancoPayload {
  logoUrl: string;
}

export interface SubirLogoBancoResponse {
  url: string;
}

export interface RolAdmin {
  id: number;
  nombre: string;
  activo: boolean;
  fechaCreacion: string;
}

export interface CrearRolPayload {
  nombre: string;
}

export interface ActualizarRolPayload {
  nombre: string;
}

export interface TipoDeGastoAdmin {
  id: number;
  nombre: string;
  activo: boolean;
  fechaCreacion: string;
}

export interface CrearTipoDeGastoPayload {
  nombre: string;
}

export interface ActualizarTipoDeGastoPayload {
  nombre: string;
}

export interface CatalogoProductoSATAdmin {
  id: number;
  claveServicio: string;
  nombre: string;
  tipoDeGastoId: number;
  tipoDeGasto: string;
  activo: boolean;
}

export interface CrearCatalogoProductoSATPayload {
  claveServicio: string;
  nombre: string;
  tipoDeGastoId: number;
}

export interface ActualizarCatalogoProductoSATPayload {
  claveServicio: string;
  nombre: string;
  tipoDeGastoId: number;
}

export interface CatalogoGastoTrabajadorAdmin {
  id: number;
  usuarioId: number;
  usuario: string;
  tipoDeGastoId: number;
  tipoDeGasto: string;
  proyectoId: number;
  proyecto: string;
  monto: number;
  fechaCreacion: string;
}

export interface CrearCatalogoGastoTrabajadorPayload {
  usuarioId: number;
  tipoDeGastoId: number;
  proyectoId: number;
  monto: number;
}

export interface ActualizarCatalogoGastoTrabajadorPayload {
  usuarioId: number;
  tipoDeGastoId: number;
  proyectoId: number;
  monto: number;
}

export interface UsuarioAsignadoCentroCosto {
  usuarioId: number;
  usuario: string;
  cuotaIndividual: number;
}

export interface UsuarioAsignadoPayload {
  usuarioId: number;
  cuotaIndividual: number;
}

export type TipoCicloCentroCosto = 'RecurrenteMensual' | 'UnicoUso';

export interface CentroCostoAdmin {
  id: number;
  nombre: string;
  codigo: string | null;
  marcaId: number;
  marca: string;
  marcaLogoUrl: string | null;
  proyectoId: number | null;
  proyecto: string | null;
  presupuestoTotal: number;
  tipoCiclo: TipoCicloCentroCosto;
  fechaInicioCiclo: string | null;
  fechaFinCiclo: string | null;
  responsableUsuarioId: number | null;
  responsableUsuario: string | null;
  activo: boolean;
  fechaCreacion: string;
  usuariosAsignados: UsuarioAsignadoCentroCosto[];
}

export interface CrearCentroCostoPayload {
  nombre: string;
  codigo: string | null;
  marcaId: number;
  proyectoId: number | null;
  presupuestoTotal: number;
  tipoCiclo: TipoCicloCentroCosto;
  fechaInicioCiclo: string | null;
  fechaFinCiclo: string | null;
  responsableUsuarioId: number | null;
  usuariosAsignados: UsuarioAsignadoPayload[];
}

export interface ActualizarCentroCostoPayload {
  nombre: string;
  codigo: string | null;
  marcaId: number;
  proyectoId: number | null;
  presupuestoTotal: number;
  tipoCiclo: TipoCicloCentroCosto;
  fechaInicioCiclo: string | null;
  fechaFinCiclo: string | null;
  responsableUsuarioId: number | null;
  usuariosAsignados: UsuarioAsignadoPayload[];
}
