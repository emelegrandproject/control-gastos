import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Usuario, UsuarioDetalle, CrearUsuarioPayload, ActualizarUsuarioPayload } from '../models/usuario.models';

@Injectable({ providedIn: 'root' })
export class UsuariosService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/usuarios`;

  listar(): Observable<Usuario[]> {
    return this.http.get<Usuario[]>(this.baseUrl);
  }

  obtenerDetalle(id: number): Observable<UsuarioDetalle> {
    return this.http.get<UsuarioDetalle>(`${this.baseUrl}/${id}/detalle`);
  }

  crear(datos: CrearUsuarioPayload): Observable<Usuario> {
    return this.http.post<Usuario>(this.baseUrl, datos);
  }

  actualizar(id: number, datos: ActualizarUsuarioPayload): Observable<Usuario> {
    return this.http.put<Usuario>(`${this.baseUrl}/${id}`, datos);
  }

  activar(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/${id}/activar`, {});
  }

  desactivar(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/${id}/desactivar`, {});
  }
}