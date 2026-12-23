import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CompaniaCatalogo, RolCatalogo, MarcaCatalogo, ProyectoCatalogo, BancoCatalogo, TipoDeGastoCatalogo,
  CompaniaAdmin, CrearCompaniaPayload, ActualizarCompaniaPayload, AsignarLogoCompaniaPayload, SubirLogoCompaniaResponse,
  MarcaAdmin, CrearMarcaPayload, ActualizarMarcaPayload, AsignarLogoMarcaPayload, SubirLogoMarcaResponse,
  ProyectoAdmin, CrearProyectoPayload, ActualizarProyectoPayload,
  BancoAdmin, CrearBancoPayload, ActualizarBancoPayload, AsignarLogoBancoPayload, SubirLogoBancoResponse,
  RolAdmin, CrearRolPayload, ActualizarRolPayload,
  TipoDeGastoAdmin, CrearTipoDeGastoPayload, ActualizarTipoDeGastoPayload,
  CatalogoProductoSATAdmin, CrearCatalogoProductoSATPayload, ActualizarCatalogoProductoSATPayload,
  CatalogoGastoTrabajadorAdmin, CrearCatalogoGastoTrabajadorPayload, ActualizarCatalogoGastoTrabajadorPayload,
  CentroCostoAdmin, CrearCentroCostoPayload, ActualizarCentroCostoPayload,
  AprobadorMarcaAdmin, UsuarioAprobadorCatalogo, CrearAprobadorMarcaPayload
} from '../models/catalogo.models';

@Injectable({ providedIn: 'root' })
export class CatalogosService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/catalogos`;

  /** Origen del backend sin el sufijo /api, ej. 'http://localhost:5297' */
  private readonly origenBackend = environment.apiUrl.replace(/\/api\/?$/, '');

  /**
   * Convierte una URL relativa que devuelve el backend (ej. '/uploads/bancos/x.png')
   * en una URL absoluta apuntando al backend, para usarla en <img src>.
   * Si ya es una URL absoluta (http/https) o es null, la devuelve tal cual.
   */
  urlArchivo(rutaRelativa: string | null): string | null {
    if (!rutaRelativa) {
      return null;
    }
    if (/^https?:\/\//i.test(rutaRelativa)) {
      return rutaRelativa;
    }
    return `${this.origenBackend}${rutaRelativa}`;
  }

  listarCompanias(): Observable<CompaniaCatalogo[]> {
    return this.http.get<CompaniaCatalogo[]>(`${this.baseUrl}/companias`);
  }

  listarRoles(): Observable<RolCatalogo[]> {
    return this.http.get<RolCatalogo[]>(`${this.baseUrl}/roles`);
  }

  listarMarcas(companiaId?: number): Observable<MarcaCatalogo[]> {
    let params = new HttpParams();
    if (companiaId != null) {
      params = params.set('companiaId', companiaId);
    }
    return this.http.get<MarcaCatalogo[]>(`${this.baseUrl}/marcas`, { params });
  }

  listarProyectos(marcaId?: number): Observable<ProyectoCatalogo[]> {
    let params = new HttpParams();
    if (marcaId != null) {
      params = params.set('marcaId', marcaId);
    }
    return this.http.get<ProyectoCatalogo[]>(`${this.baseUrl}/proyectos`, { params });
  }

  listarBancos(): Observable<BancoCatalogo[]> {
    return this.http.get<BancoCatalogo[]>(`${this.baseUrl}/bancos`);
  }

  listarTiposDeGasto(): Observable<TipoDeGastoCatalogo[]> {
    return this.http.get<TipoDeGastoCatalogo[]>(`${this.baseUrl}/tipos-de-gasto`);
  }

  // ===== Administración de Compañías =====

  listarCompaniasAdmin(): Observable<CompaniaAdmin[]> {
    return this.http.get<CompaniaAdmin[]>(`${this.baseUrl}/companias/admin`);
  }

  crearCompania(datos: CrearCompaniaPayload): Observable<CompaniaAdmin> {
    return this.http.post<CompaniaAdmin>(`${this.baseUrl}/companias`, datos);
  }

  actualizarCompania(id: number, datos: ActualizarCompaniaPayload): Observable<CompaniaAdmin> {
    return this.http.put<CompaniaAdmin>(`${this.baseUrl}/companias/${id}`, datos);
  }

  activarCompania(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/companias/${id}/activar`, {});
  }

  desactivarCompania(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/companias/${id}/desactivar`, {});
  }

  asignarLogoCompania(id: number, datos: AsignarLogoCompaniaPayload): Observable<CompaniaAdmin> {
    return this.http.patch<CompaniaAdmin>(`${this.baseUrl}/companias/${id}/logo`, datos);
  }

  subirLogoCompania(archivo: File): Observable<SubirLogoCompaniaResponse> {
    const formData = new FormData();
    formData.append('archivo', archivo);
    return this.http.post<SubirLogoCompaniaResponse>(`${environment.apiUrl}/archivos/logos-compania`, formData);
  }

  // ===== Administración de Marcas =====

  listarMarcasAdmin(companiaId?: number): Observable<MarcaAdmin[]> {
    let params = new HttpParams();
    if (companiaId != null) {
      params = params.set('companiaId', companiaId);
    }
    return this.http.get<MarcaAdmin[]>(`${this.baseUrl}/marcas/admin`, { params });
  }

  crearMarca(datos: CrearMarcaPayload): Observable<MarcaAdmin> {
    return this.http.post<MarcaAdmin>(`${this.baseUrl}/marcas`, datos);
  }

  actualizarMarca(id: number, datos: ActualizarMarcaPayload): Observable<MarcaAdmin> {
    return this.http.put<MarcaAdmin>(`${this.baseUrl}/marcas/${id}`, datos);
  }

  activarMarca(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/marcas/${id}/activar`, {});
  }

  desactivarMarca(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/marcas/${id}/desactivar`, {});
  }

  asignarLogoMarca(id: number, datos: AsignarLogoMarcaPayload): Observable<MarcaAdmin> {
    return this.http.patch<MarcaAdmin>(`${this.baseUrl}/marcas/${id}/logo`, datos);
  }

  subirLogoMarca(archivo: File): Observable<SubirLogoMarcaResponse> {
    const formData = new FormData();
    formData.append('archivo', archivo);
    return this.http.post<SubirLogoMarcaResponse>(`${environment.apiUrl}/archivos/logos-marca`, formData);
  }

  // ===== Administración de Proyectos =====

  listarProyectosAdmin(marcaId?: number): Observable<ProyectoAdmin[]> {
    let params = new HttpParams();
    if (marcaId != null) {
      params = params.set('marcaId', marcaId);
    }
    return this.http.get<ProyectoAdmin[]>(`${this.baseUrl}/proyectos/admin`, { params });
  }

  crearProyecto(datos: CrearProyectoPayload): Observable<ProyectoAdmin> {
    return this.http.post<ProyectoAdmin>(`${this.baseUrl}/proyectos`, datos);
  }

  actualizarProyecto(id: number, datos: ActualizarProyectoPayload): Observable<ProyectoAdmin> {
    return this.http.put<ProyectoAdmin>(`${this.baseUrl}/proyectos/${id}`, datos);
  }

  activarProyecto(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/proyectos/${id}/activar`, {});
  }

  desactivarProyecto(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/proyectos/${id}/desactivar`, {});
  }

  // ===== Administración de Roles =====

  listarRolesAdmin(): Observable<RolAdmin[]> {
    return this.http.get<RolAdmin[]>(`${this.baseUrl}/roles/admin`);
  }

  crearRol(datos: CrearRolPayload): Observable<RolAdmin> {
    return this.http.post<RolAdmin>(`${this.baseUrl}/roles`, datos);
  }

  actualizarRol(id: number, datos: ActualizarRolPayload): Observable<RolAdmin> {
    return this.http.put<RolAdmin>(`${this.baseUrl}/roles/${id}`, datos);
  }

  activarRol(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/roles/${id}/activar`, {});
  }

  desactivarRol(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/roles/${id}/desactivar`, {});
  }

  // ===== Administración de Bancos =====

  listarBancosAdmin(): Observable<BancoAdmin[]> {
    return this.http.get<BancoAdmin[]>(`${this.baseUrl}/bancos/admin`);
  }

  crearBanco(datos: CrearBancoPayload): Observable<BancoAdmin> {
    return this.http.post<BancoAdmin>(`${this.baseUrl}/bancos`, datos);
  }

  actualizarBanco(id: number, datos: ActualizarBancoPayload): Observable<BancoAdmin> {
    return this.http.put<BancoAdmin>(`${this.baseUrl}/bancos/${id}`, datos);
  }

  activarBanco(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/bancos/${id}/activar`, {});
  }

  desactivarBanco(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/bancos/${id}/desactivar`, {});
  }

  asignarLogoBanco(id: number, datos: AsignarLogoBancoPayload): Observable<BancoAdmin> {
    return this.http.patch<BancoAdmin>(`${this.baseUrl}/bancos/${id}/logo`, datos);
  }

  subirLogoBanco(archivo: File): Observable<SubirLogoBancoResponse> {
    const formData = new FormData();
    formData.append('archivo', archivo);
    return this.http.post<SubirLogoBancoResponse>(`${environment.apiUrl}/archivos/logos-banco`, formData);
  }

  // ===== Administración de Tipos de gasto =====

  listarTiposDeGastoAdmin(): Observable<TipoDeGastoAdmin[]> {
    return this.http.get<TipoDeGastoAdmin[]>(`${this.baseUrl}/tipos-de-gasto/admin`);
  }

  crearTipoDeGasto(datos: CrearTipoDeGastoPayload): Observable<TipoDeGastoAdmin> {
    return this.http.post<TipoDeGastoAdmin>(`${this.baseUrl}/tipos-de-gasto`, datos);
  }

  actualizarTipoDeGasto(id: number, datos: ActualizarTipoDeGastoPayload): Observable<TipoDeGastoAdmin> {
    return this.http.put<TipoDeGastoAdmin>(`${this.baseUrl}/tipos-de-gasto/${id}`, datos);
  }

  activarTipoDeGasto(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/tipos-de-gasto/${id}/activar`, {});
  }

  desactivarTipoDeGasto(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/tipos-de-gasto/${id}/desactivar`, {});
  }

  // ===== Administración de Catálogo de productos SAT =====

  listarCatalogoProductosSATAdmin(tipoDeGastoId?: number): Observable<CatalogoProductoSATAdmin[]> {
    let params = new HttpParams();
    if (tipoDeGastoId != null) {
      params = params.set('tipoDeGastoId', tipoDeGastoId);
    }
    return this.http.get<CatalogoProductoSATAdmin[]>(`${this.baseUrl}/catalogo-productos-sat/admin`, { params });
  }

  crearCatalogoProductoSAT(datos: CrearCatalogoProductoSATPayload): Observable<CatalogoProductoSATAdmin> {
    return this.http.post<CatalogoProductoSATAdmin>(`${this.baseUrl}/catalogo-productos-sat`, datos);
  }

  actualizarCatalogoProductoSAT(id: number, datos: ActualizarCatalogoProductoSATPayload): Observable<CatalogoProductoSATAdmin> {
    return this.http.put<CatalogoProductoSATAdmin>(`${this.baseUrl}/catalogo-productos-sat/${id}`, datos);
  }

  activarCatalogoProductoSAT(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/catalogo-productos-sat/${id}/activar`, {});
  }

  desactivarCatalogoProductoSAT(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/catalogo-productos-sat/${id}/desactivar`, {});
  }

  // ===== Administración de Catálogo de gasto por trabajador =====

  listarCatalogoGastoTrabajador(): Observable<CatalogoGastoTrabajadorAdmin[]> {
    return this.http.get<CatalogoGastoTrabajadorAdmin[]>(`${this.baseUrl}/catalogo-gasto-trabajador`);
  }

  crearCatalogoGastoTrabajador(datos: CrearCatalogoGastoTrabajadorPayload): Observable<CatalogoGastoTrabajadorAdmin> {
    return this.http.post<CatalogoGastoTrabajadorAdmin>(`${this.baseUrl}/catalogo-gasto-trabajador`, datos);
  }

  actualizarCatalogoGastoTrabajador(id: number, datos: ActualizarCatalogoGastoTrabajadorPayload): Observable<CatalogoGastoTrabajadorAdmin> {
    return this.http.put<CatalogoGastoTrabajadorAdmin>(`${this.baseUrl}/catalogo-gasto-trabajador/${id}`, datos);
  }

  eliminarCatalogoGastoTrabajador(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/catalogo-gasto-trabajador/${id}`);
  }

  listarCentrosCosto(marcaId?: number): Observable<CentroCostoAdmin[]> {
    let params = new HttpParams();
    if (marcaId != null) {
      params = params.set('marcaId', marcaId);
    }
    return this.http.get<CentroCostoAdmin[]>(`${this.baseUrl}/centros-costo`, { params });
  }

  // ===== Administración de Centros de Costo =====

  listarCentrosCostoAdmin(marcaId?: number): Observable<CentroCostoAdmin[]> {
    let params = new HttpParams();
    if (marcaId != null) {
      params = params.set('marcaId', marcaId);
    }
    return this.http.get<CentroCostoAdmin[]>(`${this.baseUrl}/centros-costo/admin`, { params });
  }

  crearCentroCosto(datos: CrearCentroCostoPayload): Observable<CentroCostoAdmin> {
    return this.http.post<CentroCostoAdmin>(`${this.baseUrl}/centros-costo`, datos);
  }

  actualizarCentroCosto(id: number, datos: ActualizarCentroCostoPayload): Observable<CentroCostoAdmin> {
    return this.http.put<CentroCostoAdmin>(`${this.baseUrl}/centros-costo/${id}`, datos);
  }

  activarCentroCosto(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/centros-costo/${id}/activar`, {});
  }

  desactivarCentroCosto(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/centros-costo/${id}/desactivar`, {});
  }

  // ===== Administración de Aprobador por Marca =====
  //
  // Nuevo (10 dic 2026): antes se asignaba manual por SQL directo contra la
  // tabla AprobadorMarcas. No tiene "activar/desactivar" porque no existe
  // un flag Activo en esa tabla — la acción es eliminar directamente.

  listarAprobadorMarcasAdmin(marcaId?: number): Observable<AprobadorMarcaAdmin[]> {
    let params = new HttpParams();
    if (marcaId != null) {
      params = params.set('marcaId', marcaId);
    }
    return this.http.get<AprobadorMarcaAdmin[]>(`${this.baseUrl}/aprobador-marcas/admin`, { params });
  }

  listarUsuariosAprobadores(): Observable<UsuarioAprobadorCatalogo[]> {
    return this.http.get<UsuarioAprobadorCatalogo[]>(`${this.baseUrl}/usuarios-aprobadores`);
  }

  // Regresa una lista (0, 1 o 2 registros creados): si uno de los 2
  // usuarios ya estaba asignado a esa marca, no se duplica ni truena, solo
  // no aparece en la lista de regreso.
  crearAprobadorMarca(datos: CrearAprobadorMarcaPayload): Observable<AprobadorMarcaAdmin[]> {
    return this.http.post<AprobadorMarcaAdmin[]>(`${this.baseUrl}/aprobador-marcas`, datos);
  }

  eliminarAprobadorMarca(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/aprobador-marcas/${id}`);
  }

}
