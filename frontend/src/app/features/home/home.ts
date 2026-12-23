import { Component, OnInit, inject, signal } from '@angular/core';
import { JsonPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { environment } from '../../../environments/environment';
import { AuthService } from '../../core/services/auth';

interface MeResponse {
  id: string;
  correo: string;
  nombre: string;
  rol: string;
  marcaId: string;
}

@Component({
  selector: 'app-home',
  imports: [JsonPipe, RouterLink, MatCardModule, MatButtonModule],
  templateUrl: './home.html',
  styleUrl: './home.scss'
})
export class Home implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly authService = inject(AuthService);

  protected readonly me = signal<MeResponse | null>(null);

  ngOnInit(): void {
    this.http.get<MeResponse>(`${environment.apiUrl}/auth/me`).subscribe({
      next: (respuesta) => this.me.set(respuesta)
    });
  }

  protected cerrarSesion(): void {
    this.authService.logout();
  }
}
