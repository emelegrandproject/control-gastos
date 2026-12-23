import { Injectable, computed, signal, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { LoginRequest, LoginResponse } from '../models/auth.models';

const TOKEN_KEY = 'controlGastosToken';
const USUARIO_KEY = 'controlGastosUsuario';
const CORREO_RECORDADO_KEY = 'controlGastosCorreoRecordado';

export interface UsuarioSesion {
  nombreCompleto: string;
  correoCorporativo: string;
  rol: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly usuarioSignal = signal<UsuarioSesion | null>(this.leerUsuarioGuardado());

  readonly usuario = this.usuarioSignal.asReadonly();
  readonly estaAutenticado = computed(() => !!this.usuarioSignal());

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${environment.apiUrl}/auth/login`, request).pipe(
      tap((respuesta) => {
        localStorage.setItem(TOKEN_KEY, respuesta.token);
        const usuario: UsuarioSesion = {
          nombreCompleto: respuesta.nombreCompleto,
          correoCorporativo: respuesta.correoCorporativo,
          rol: respuesta.rol
        };
        localStorage.setItem(USUARIO_KEY, JSON.stringify(usuario));
        this.usuarioSignal.set(usuario);
      })
    );
  }

  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USUARIO_KEY);
    this.usuarioSignal.set(null);
    this.router.navigateByUrl('/login');
  }

  obtenerToken(): string | null {
    return localStorage.getItem(TOKEN_KEY);
  }

  existeCorreo(correo: string): Observable<{ existe: boolean }> {
    return this.http.get<{ existe: boolean }>(`${environment.apiUrl}/auth/existe-correo`, {
      params: { correo }
    });
  }

  obtenerCorreoRecordado(): string | null {
    return localStorage.getItem(CORREO_RECORDADO_KEY);
  }

  recordarCorreo(correo: string): void {
    localStorage.setItem(CORREO_RECORDADO_KEY, correo);
  }

  olvidarCorreoRecordado(): void {
    localStorage.removeItem(CORREO_RECORDADO_KEY);
  }

  private leerUsuarioGuardado(): UsuarioSesion | null {
    const guardado = localStorage.getItem(USUARIO_KEY);
    return guardado ? JSON.parse(guardado) as UsuarioSesion : null;
  }
}