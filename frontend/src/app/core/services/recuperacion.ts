import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface ActivarCuentaPayload {
  correoCorporativo: string;
  codigo: string;
  nuevaContrasena: string;
  confirmarContrasena: string;
}

@Injectable({ providedIn: 'root' })
export class RecuperacionService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/auth`;

  olvideContrasena(correoCorporativo: string): Observable<{ mensaje: string }> {
    return this.http.post<{ mensaje: string }>(`${this.baseUrl}/olvide-contrasena`, { correoCorporativo });
  }

  activarCuenta(datos: ActivarCuentaPayload): Observable<{ mensaje: string }> {
    return this.http.post<{ mensaje: string }>(`${this.baseUrl}/activar-cuenta`, datos);
  }
}