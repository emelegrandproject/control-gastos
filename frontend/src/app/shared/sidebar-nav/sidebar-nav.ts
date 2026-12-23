// ============================================================
// REEMPLAZA: tu carpeta real de sidebar-nav (confirmada por los
// archivos que adjuntaste): sidebar-nav.ts
// ============================================================
// Único cambio: se agrega "Aprobador por Marca" al arreglo `catalogos`,
// en orden alfabético junto con los demás. Nada más se modificó.
// ============================================================

import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { MatIconModule } from '@angular/material/icon';
import { AuthService } from '../../core/services/auth';

interface ItemCatalogo {
  etiqueta: string;
  ruta: string;
  icono: string;
}

@Component({
  selector: 'app-sidebar-nav',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, MatIconModule],
  templateUrl: './sidebar-nav.html',
  styleUrl: './sidebar-nav.scss'
})
export class SidebarNav {
  protected readonly authService = inject(AuthService);

  protected readonly colapsado = signal(true);
  protected readonly catalogosAbierto = signal(false);

  protected readonly catalogos: ItemCatalogo[] = [
    { etiqueta: 'Aprobador por Marca', ruta: '/aprobador-marcas', icono: 'verified_user' },
    { etiqueta: 'Bancos', ruta: '/bancos', icono: 'attach_money' },
    { etiqueta: 'Claves SAT', ruta: '/catalogo-productos-sat', icono: 'library_books' },
    { etiqueta: 'Compañías', ruta: '/companias', icono: 'source_environment' },
    { etiqueta: 'Centro de Costo', ruta: '/centros-costo', icono: 'account_balance' },
	{ etiqueta: 'Gastos por Trabajador', ruta: '/catalogo-gasto-trabajador', icono: 'badge' },
    { etiqueta: 'Marcas', ruta: '/marcas', icono: 'style' },
    { etiqueta: 'Proyectos', ruta: '/proyectos', icono: 'rocket_launch' },
    { etiqueta: 'Roles', ruta: '/roles', icono: 'settings_b_roll' },
    { etiqueta: 'Tipo de Gasto', ruta: '/tipos-de-gasto', icono: 'price_check' },
    { etiqueta: 'Usuarios', ruta: '/usuarios', icono: 'manage_accounts' }
  ];

  protected toggleSidebar(): void {
    this.colapsado.update((valor) => !valor);
    if (this.colapsado()) {
      this.catalogosAbierto.set(false);
    }
  }

  protected toggleCatalogos(): void {
    if (this.colapsado()) {
      this.colapsado.set(false);
    }
    this.catalogosAbierto.update((valor) => !valor);
  }

  protected cerrarSesion(): void {
    this.authService.logout();
  }
}
