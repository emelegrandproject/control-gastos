// ============================================================
// REEMPLAZA: src/app/core/services/transacciones.ts
// ============================================================
// Cambio de esta entrega (3 dic 2026): nuevo método obtenerMiResumen()
// para GET /transacciones/mi-resumen (indicadores de "Mi transacción").
// El resto no cambió.
//
// Cambio de esta entrega (7 dic 2026, Caso 4 punto 5): nuevos métodos
// solicitarReactivacion() / responderReactivacion() (reemplazan el flujo
// directo de reactivar(), que queda en desuso sin borrarse).
// ============================================================

import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  Transaccion, TransaccionHistorial, EstadoTransaccion,
  CrearTransaccionPayload, AprobarTransaccionPayload, RechazarTransaccionPayload,
  EditarYReenviarTransaccionPayload, CancelarTransaccionPayload, DepositarTransaccionPayload,
  OpcionesTipoGastoResponse, AgregarComprobantePayload,
  AplicarDescuentosResponse, ReactivarTransaccionPayload, TransaccionDescuento,
  SolicitarReactivacionPayload, ResponderReactivacionPayload,
  SubirComprobanteResponse, ListarTransaccionesFiltro, ResumenMensual,
  OpcionesFiltroTransacciones
} from '../models/transaccion.models';

@Injectable({ providedIn: 'root' })
export class TransaccionesService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/transacciones`;

  listar(marcaId?: number, estado?: EstadoTransaccion): Observable<Transaccion[]> {
    let params = new HttpParams();
    if (marcaId != null) {
      params = params.set('marcaId', marcaId);
    }
    if (estado != null) {
      params = params.set('estado', estado);
    }
    return this.http.get<Transaccion[]>(this.baseUrl, { params });
  }

  // Panel de Administrador/Finanzas: listado con filtros (usuario, marca,
  // estado numérico, rangos de FechaCreacion y FechaDeposito). Espeja
  // ListarTransaccionesFiltro / GET /transacciones del backend.
  listarConFiltro(filtro: ListarTransaccionesFiltro): Observable<Transaccion[]> {
    let params = new HttpParams();
    if (filtro.usuarioId != null) {
      params = params.set('usuarioId', filtro.usuarioId);
    }
    if (filtro.marcaId != null) {
      params = params.set('marcaId', filtro.marcaId);
    }
    if (filtro.estado != null) {
      params = params.set('estado', filtro.estado);
    }
    if (filtro.fechaCreacionDesde) {
      params = params.set('fechaCreacionDesde', filtro.fechaCreacionDesde);
    }
    if (filtro.fechaCreacionHasta) {
      params = params.set('fechaCreacionHasta', filtro.fechaCreacionHasta);
    }
    if (filtro.fechaDepositoDesde) {
      params = params.set('fechaDepositoDesde', filtro.fechaDepositoDesde);
    }
    if (filtro.fechaDepositoHasta) {
      params = params.set('fechaDepositoHasta', filtro.fechaDepositoHasta);
    }
    return this.http.get<Transaccion[]>(this.baseUrl, { params });
  }

  // Opciones en cascada (estilo Excel/Power BI) de los 3 dropdowns del
  // panel de Administrador/Finanzas: cada lista llega ya acotada por los
  // OTROS filtros activos, ignorando su propia dimensión (18 dic 2026).
  // Se le pasa el mismo filtro que a listarConFiltro — el backend se
  // encarga de ignorar, para cada lista, el filtro que le corresponde.
  obtenerOpcionesFiltro(filtro: ListarTransaccionesFiltro): Observable<OpcionesFiltroTransacciones> {
    let params = new HttpParams();
    if (filtro.usuarioId != null) {
      params = params.set('usuarioId', filtro.usuarioId);
    }
    if (filtro.marcaId != null) {
      params = params.set('marcaId', filtro.marcaId);
    }
    if (filtro.estado != null) {
      params = params.set('estado', filtro.estado);
    }
    if (filtro.fechaCreacionDesde) {
      params = params.set('fechaCreacionDesde', filtro.fechaCreacionDesde);
    }
    if (filtro.fechaCreacionHasta) {
      params = params.set('fechaCreacionHasta', filtro.fechaCreacionHasta);
    }
    if (filtro.fechaDepositoDesde) {
      params = params.set('fechaDepositoDesde', filtro.fechaDepositoDesde);
    }
    if (filtro.fechaDepositoHasta) {
      params = params.set('fechaDepositoHasta', filtro.fechaDepositoHasta);
    }
    return this.http.get<OpcionesFiltroTransacciones>(`${this.baseUrl}/opciones-filtro`, { params });
  }

  obtenerPorId(id: number): Observable<Transaccion> {
    return this.http.get<Transaccion>(`${this.baseUrl}/${id}`);
  }

  obtenerHistorial(id: number): Observable<TransaccionHistorial[]> {
    return this.http.get<TransaccionHistorial[]>(`${this.baseUrl}/${id}/historial`);
  }

  // Indicadores de "Mi transacción" (Cuenta Individual, Gastado, Saldo,
  // Excedente Comprobado, Remanente) del mes en curso — exclusivo del
  // propio usuario autenticado (el backend resuelve el usuario del token).
  obtenerMiResumen(): Observable<ResumenMensual> {
    return this.http.get<ResumenMensual>(`${this.baseUrl}/mi-resumen`);
  }

  crear(datos: CrearTransaccionPayload): Observable<Transaccion> {
    return this.http.post<Transaccion>(this.baseUrl, datos);
  }

  aprobar(id: number, datos: AprobarTransaccionPayload): Observable<Transaccion> {
    return this.http.patch<Transaccion>(`${this.baseUrl}/${id}/aprobar`, datos);
  }

  rechazar(id: number, datos: RechazarTransaccionPayload): Observable<Transaccion> {
    return this.http.patch<Transaccion>(`${this.baseUrl}/${id}/rechazar`, datos);
  }

  editarYReenviar(id: number, datos: EditarYReenviarTransaccionPayload): Observable<Transaccion> {
    return this.http.patch<Transaccion>(`${this.baseUrl}/${id}/editar-reenviar`, datos);
  }

  // "Eliminar solicitud": DELETE con cuerpo (el backend exige el motivo
  // obligatorio en CancelarTransaccionRequest). HttpClient.delete admite
  // un body dentro de las opciones.
  cancelar(id: number, datos: CancelarTransaccionPayload): Observable<Transaccion> {
    return this.http.delete<Transaccion>(`${this.baseUrl}/${id}`, { body: datos });
  }

  depositar(id: number, datos: DepositarTransaccionPayload): Observable<Transaccion> {
    return this.http.patch<Transaccion>(`${this.baseUrl}/${id}/depositar`, datos);
  }

  obtenerOpcionesTipoGasto(claveProductoServicio: string): Observable<OpcionesTipoGastoResponse> {
    const params = new HttpParams().set('claveProductoServicio', claveProductoServicio);
    return this.http.get<OpcionesTipoGastoResponse>(`${this.baseUrl}/catalogo-sat/opciones-tipo-gasto`, { params });
  }

  agregarComprobante(id: number, datos: AgregarComprobantePayload): Observable<Transaccion> {
    return this.http.post<Transaccion>(`${this.baseUrl}/${id}/comprobantes`, datos);
  }

  // ===== Job de descuentos (remanente vencido) =====

  aplicarDescuentos(): Observable<AplicarDescuentosResponse> {
    return this.http.post<AplicarDescuentosResponse>(`${this.baseUrl}/jobs/aplicar-descuentos`, {});
  }

  // NOTA (7 dic 2026): flujo directo en desuso — ver solicitarReactivacion/
  // responderReactivacion más abajo (Caso 4 punto 5).
  reactivar(id: number, datos: ReactivarTransaccionPayload): Observable<Transaccion> {
    return this.http.patch<Transaccion>(`${this.baseUrl}/${id}/reactivar`, datos);
  }

  // El Aprobador Ejecutivo de la marca solicita que Administrador/Finanzas
  // reactiven una transacción en Descuento (Caso 4 punto 5, 7 dic 2026).
  solicitarReactivacion(id: number, datos: SolicitarReactivacionPayload): Observable<Transaccion> {
    return this.http.patch<Transaccion>(`${this.baseUrl}/${id}/solicitar-reactivacion`, datos);
  }

  // Administrador o Finanzas responden una solicitud de reactivación
  // (Estado = Reactivar): aceptar = true o false, ambos con comentario.
  responderReactivacion(id: number, datos: ResponderReactivacionPayload): Observable<Transaccion> {
    return this.http.patch<Transaccion>(`${this.baseUrl}/${id}/responder-reactivacion`, datos);
  }

  obtenerDescuentos(id: number): Observable<TransaccionDescuento[]> {
    return this.http.get<TransaccionDescuento[]>(`${this.baseUrl}/${id}/descuentos`);
  }

  // ===== Subida de archivos (comprobantes) =====

  subirComprobante(archivo: File): Observable<SubirComprobanteResponse> {
    const formData = new FormData();
    formData.append('archivo', archivo);
    return this.http.post<SubirComprobanteResponse>(`${environment.apiUrl}/archivos/comprobantes-transaccion`, formData);
  }
}
