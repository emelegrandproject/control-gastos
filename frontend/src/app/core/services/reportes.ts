// ============================================================
// NUEVO ARCHIVO: src/app/core/services/reportes.ts
// ============================================================
// (Este archivo se te envió con extensión .txt solo para que no se
// confunda con el componente de pantalla, que también se llama
// "reportes.ts" pero vive en una carpeta distinta. Al guardarlo en tu
// proyecto, el nombre real del archivo debe ser reportes.ts, dentro de
// core/services/ — no features/reportes/.)
//
// Mismo patrón de HttpClient + environment.apiUrl + HttpParams que el
// resto de servicios del proyecto (ver transacciones.ts). Apunta al
// nuevo ReportesController.cs del backend (api/reportes/...).

import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  FiltroReporte, ResumenCentroCosto, ResumenUsuario, DashboardEstatus,
  OpcionesFiltroReporte, SankeyEstatus
} from '../models/reporte.models';

@Injectable({ providedIn: 'root' })
export class ReportesService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/reportes`;

  private construirParams(filtro: FiltroReporte): HttpParams {
    let params = new HttpParams();
    if (filtro.marcaId != null) params = params.set('marcaId', filtro.marcaId);
    if (filtro.mes != null) params = params.set('mes', filtro.mes);
    if (filtro.anio != null) params = params.set('anio', filtro.anio);
    if (filtro.fechaDesde) params = params.set('fechaDesde', filtro.fechaDesde);
    if (filtro.fechaHasta) params = params.set('fechaHasta', filtro.fechaHasta);
    // Nuevos (20 dic 2026): solo relevantes para Centros de Costo, pero no
    // está de más mandarlos siempre — el backend los ignora donde no aplica.
    if (filtro.estado != null) params = params.set('estado', filtro.estado);
    if (filtro.usuarioId != null) params = params.set('usuarioId', filtro.usuarioId);
    return params;
  }

  obtenerResumenCentrosCosto(filtro: FiltroReporte): Observable<ResumenCentroCosto[]> {
    return this.http.get<ResumenCentroCosto[]>(`${this.baseUrl}/resumen-centros-costo`, {
      params: this.construirParams(filtro)
    });
  }

  obtenerResumenUsuarios(filtro: FiltroReporte): Observable<ResumenUsuario[]> {
    return this.http.get<ResumenUsuario[]>(`${this.baseUrl}/resumen-usuarios`, {
      params: this.construirParams(filtro)
    });
  }

  obtenerDashboardEstatus(filtro: FiltroReporte): Observable<DashboardEstatus> {
    return this.http.get<DashboardEstatus>(`${this.baseUrl}/dashboard-estatus`, {
      params: this.construirParams(filtro)
    });
  }

  // Nuevos (20 dic 2026):

  // Opciones en cascada (Estatus/Usuario/Marca) para la pestaña Centros de
  // Costo — mismo patrón que /transacciones/opciones-filtro.
  obtenerOpcionesFiltro(filtro: FiltroReporte): Observable<OpcionesFiltroReporte> {
    return this.http.get<OpcionesFiltroReporte>(`${this.baseUrl}/opciones-filtro`, {
      params: this.construirParams(filtro)
    });
  }

  // Datos del Sankey de 1 nivel (Total -> 11 ramas de Estatus) de la
  // pestaña Dashboard.
  obtenerSankeyEstatus(filtro: FiltroReporte): Observable<SankeyEstatus> {
    return this.http.get<SankeyEstatus>(`${this.baseUrl}/sankey-estatus`, {
      params: this.construirParams(filtro)
    });
  }

  // Los 3 exportan directo el .xlsx como blob, para descargarlo en el navegador.
  exportarResumenCentrosCosto(filtro: FiltroReporte): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/resumen-centros-costo/exportar`, {
      params: this.construirParams(filtro),
      responseType: 'blob'
    });
  }

  exportarResumenUsuarios(filtro: FiltroReporte): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/resumen-usuarios/exportar`, {
      params: this.construirParams(filtro),
      responseType: 'blob'
    });
  }

  exportarTransacciones(filtro: FiltroReporte): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/transacciones/exportar`, {
      params: this.construirParams(filtro),
      responseType: 'blob'
    });
  }
}
