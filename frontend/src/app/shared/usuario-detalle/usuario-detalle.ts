// ============================================================
// REEMPLAZA el archivo existente en:
// src/app/shared/usuario-detalle/usuario-detalle.ts
// ============================================================
// Cambio de esta entrega (1 dic 2026): se quita el import de
// DecimalPipe — ya no se usa en el template porque se eliminó el
// bloque "Presupuesto mensual" (el único lugar que lo necesitaba).
// Sin ningún otro cambio de lógica.
// ============================================================

import { Component, Input, OnChanges, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { UsuariosService } from '../../core/services/usuarios';
import { CatalogosService } from '../../core/services/catalogos';
import { UsuarioDetalle as UsuarioDetalleModelo, enmascararTarjeta } from '../../core/models/usuario.models';
import { BancoCatalogo } from '../../core/models/catalogo.models';

@Component({
  selector: 'app-usuario-detalle',
  imports: [DatePipe, MatProgressSpinnerModule],
  templateUrl: './usuario-detalle.html',
  styleUrl: './usuario-detalle.scss'
})
export class UsuarioDetalle implements OnChanges {
  private readonly usuariosService = inject(UsuariosService);
  private readonly catalogosService = inject(CatalogosService);

  @Input({ required: true }) usuarioId!: number;

  protected readonly usuario = signal<UsuarioDetalleModelo | null>(null);
  protected readonly bancoSeleccionado = signal<BancoCatalogo | null>(null);
  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);

  // Se dispara cada vez que el padre cambia el usuarioId (p. ej. el
  // usuario hace click en "Ver detalle" de otra fila mientras el panel
  // ya está abierto), igual que el patrón de transaccion-detalle.
  ngOnChanges(): void {
    this.cargar();
  }

  private cargar(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);
    this.usuario.set(null);
    this.bancoSeleccionado.set(null);

    this.usuariosService.obtenerDetalle(this.usuarioId).subscribe({
      next: (usuario) => {
        this.usuario.set(usuario);
        this.cargando.set(false);

        this.catalogosService.listarBancos().subscribe({
          next: (bancos) => {
            const banco = bancos.find((b) => b.id === usuario.bancoId) ?? null;
            this.bancoSeleccionado.set(banco);
          }
        });
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar la información del usuario.');
        this.cargando.set(false);
      }
    });
  }

  protected nombreBanco(): string {
    const banco = this.bancoSeleccionado();
    if (banco) {
      return banco.nombre;
    }
    const u = this.usuario();
    return u ? `Banco #${u.bancoId}` : '';
  }

  protected urlLogoBanco(): string | null {
    const banco = this.bancoSeleccionado();
    return banco ? this.catalogosService.urlArchivo(banco.logoUrl) : null;
  }

  protected numeroTarjetaEnmascarado(): string {
    return enmascararTarjeta(this.usuario()?.numeroTarjeta);
  }
}
