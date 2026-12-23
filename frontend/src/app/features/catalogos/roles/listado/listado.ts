import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { CatalogosService } from '../../../../core/services/catalogos';
import { RolAdmin } from '../../../../core/models/catalogo.models';
import { ConfirmDialog, ConfirmDialogData } from '../../../../shared/confirm-dialog/confirm-dialog';
import { RolDialog, RolDialogData } from '../../../../shared/rol-dialog/rol-dialog';

@Component({
  selector: 'app-roles-listado',
  imports: [
    ReactiveFormsModule,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatButtonModule,
    MatProgressSpinnerModule,
    MatFormFieldModule,
    MatInputModule,
    MatDialogModule,
    MatIconModule,
    MatTooltipModule
  ],
  templateUrl: './listado.html',
  styleUrl: './listado.scss'
})
export class RolesListado implements OnInit {
  private readonly catalogosService = inject(CatalogosService);
  private readonly dialog = inject(MatDialog);

  protected readonly columnas = ['id', 'nombre', 'activo', 'acciones'];
  protected readonly roles = signal<RolAdmin[]>([]);
  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly orden = signal<Sort>({ active: '', direction: '' });

  protected readonly paginaActual = signal(0);
  protected readonly tamanoPagina = 21;

  protected readonly busquedaControl = new FormControl('', { nonNullable: true });
  private readonly busqueda = toSignal(this.busquedaControl.valueChanges, { initialValue: '' });

  private readonly rolesFiltrados = computed(() => {
    const texto = this.busqueda().trim().toLowerCase();
    if (!texto) {
      return this.roles();
    }
    return this.roles().filter((r) => r.nombre.toLowerCase().includes(texto));
  });

  protected readonly rolesOrdenados = computed(() => {
    const { active, direction } = this.orden();
    const lista = [...this.rolesFiltrados()];
    if (!active || !direction) {
      return lista;
    }
    const factor = direction === 'asc' ? 1 : -1;
    return lista.sort((a, b) => {
      const valorA = a[active as keyof RolAdmin];
      const valorB = b[active as keyof RolAdmin];
      if (valorA == null || valorB == null) {
        return 0;
      }
      if (typeof valorA === 'number' && typeof valorB === 'number') {
        return (valorA - valorB) * factor;
      }
      if (typeof valorA === 'boolean' && typeof valorB === 'boolean') {
        return (valorA === valorB ? 0 : valorA ? 1 : -1) * factor;
      }
      return String(valorA).localeCompare(String(valorB)) * factor;
    });
  });

  protected readonly rolesPaginados = computed(() => {
    const inicio = this.paginaActual() * this.tamanoPagina;
    return this.rolesOrdenados().slice(inicio, inicio + this.tamanoPagina);
  });

  ngOnInit(): void {
    this.cargarRoles();
    this.busquedaControl.valueChanges.subscribe(() => this.paginaActual.set(0));
  }

  protected cargarRoles(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);

    this.catalogosService.listarRolesAdmin().subscribe({
      next: (roles) => {
        this.roles.set(roles);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar el listado de roles.');
        this.cargando.set(false);
      }
    });
  }

  protected ordenarPor(sort: Sort): void {
    this.orden.set(sort);
    this.paginaActual.set(0);
  }

  protected cambiarPagina(evento: PageEvent): void {
    this.paginaActual.set(evento.pageIndex);
  }

  protected nuevoRol(): void {
    const dialogRef = this.dialog.open(RolDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: {} satisfies RolDialogData
    });

    dialogRef.afterClosed().subscribe((guardado) => {
      if (guardado) {
        this.cargarRoles();
      }
    });
  }

  protected editarRol(rol: RolAdmin): void {
    const dialogRef = this.dialog.open(RolDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: { rolId: rol.id } satisfies RolDialogData
    });

    dialogRef.afterClosed().subscribe((guardado) => {
      if (guardado) {
        this.cargarRoles();
      }
    });
  }

  protected cambiarEstado(rol: RolAdmin, nuevoValor: boolean): void {
    if (!nuevoValor) {
      const dialogRef = this.dialog.open(ConfirmDialog, {
        width: '420px',
        data: {
          titulo: 'Desactivar rol',
          mensaje: `¿Seguro que quieres desactivar a ${rol.nombre}?`,
          textoConfirmar: 'Desactivar'
        } satisfies ConfirmDialogData
      });

      dialogRef.afterClosed().subscribe((confirmado) => {
        if (confirmado) {
          this.aplicarCambioEstado(rol, false);
        }
      });
      return;
    }

    this.aplicarCambioEstado(rol, true);
  }

  private aplicarCambioEstado(rol: RolAdmin, nuevoValor: boolean): void {
    const accion = nuevoValor ? this.catalogosService.activarRol(rol.id) : this.catalogosService.desactivarRol(rol.id);

    accion.subscribe({
      next: () => {
        this.roles.update((lista) => lista.map((r) => (r.id === rol.id ? { ...r, activo: nuevoValor } : r)));
      },
      error: () => {
        this.errorMensaje.set(`No se pudo cambiar el estado de ${rol.nombre}.`);
      }
    });
  }
}
