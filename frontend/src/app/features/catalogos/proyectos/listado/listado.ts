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
import { ProyectoAdmin } from '../../../../core/models/catalogo.models';
import { ConfirmDialog, ConfirmDialogData } from '../../../../shared/confirm-dialog/confirm-dialog';
import { ProyectoDialog, ProyectoDialogData } from '../../../../shared/proyecto-dialog/proyecto-dialog';

@Component({
  selector: 'app-proyectos-listado',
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
export class ProyectosListado implements OnInit {
  private readonly catalogosService = inject(CatalogosService);
  private readonly dialog = inject(MatDialog);

  protected readonly columnas = ['id', 'nombre', 'notificacion', 'marca', 'activo', 'acciones'];
  protected readonly proyectos = signal<ProyectoAdmin[]>([]);
  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly orden = signal<Sort>({ active: '', direction: '' });

  protected readonly paginaActual = signal(0);
  protected readonly tamanoPagina = 21;

  protected readonly busquedaControl = new FormControl('', { nonNullable: true });
  private readonly busqueda = toSignal(this.busquedaControl.valueChanges, { initialValue: '' });

  private readonly proyectosFiltrados = computed(() => {
    const texto = this.busqueda().trim().toLowerCase();
    if (!texto) {
      return this.proyectos();
    }
    return this.proyectos().filter((p) =>
      p.nombre.toLowerCase().includes(texto) ||
      p.marca.toLowerCase().includes(texto)
    );
  });

  protected readonly proyectosOrdenados = computed(() => {
    const { active, direction } = this.orden();
    const lista = [...this.proyectosFiltrados()];
    if (!active || !direction) {
      return lista;
    }
    const factor = direction === 'asc' ? 1 : -1;
    return lista.sort((a, b) => {
      const valorA = a[active as keyof ProyectoAdmin];
      const valorB = b[active as keyof ProyectoAdmin];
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

  protected readonly proyectosPaginados = computed(() => {
    const inicio = this.paginaActual() * this.tamanoPagina;
    return this.proyectosOrdenados().slice(inicio, inicio + this.tamanoPagina);
  });

  ngOnInit(): void {
    this.cargarProyectos();
    this.busquedaControl.valueChanges.subscribe(() => this.paginaActual.set(0));
  }

  protected cargarProyectos(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);

    this.catalogosService.listarProyectosAdmin().subscribe({
      next: (proyectos) => {
        this.proyectos.set(proyectos);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar el listado de proyectos.');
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

  protected nuevoProyecto(): void {
    const dialogRef = this.dialog.open(ProyectoDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: {} satisfies ProyectoDialogData
    });

    dialogRef.afterClosed().subscribe((guardado) => {
      if (guardado) {
        this.cargarProyectos();
      }
    });
  }

  protected editarProyecto(proyecto: ProyectoAdmin): void {
    const dialogRef = this.dialog.open(ProyectoDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: { proyectoId: proyecto.id } satisfies ProyectoDialogData
    });

    dialogRef.afterClosed().subscribe((guardado) => {
      if (guardado) {
        this.cargarProyectos();
      }
    });
  }

  protected cambiarEstado(proyecto: ProyectoAdmin, nuevoValor: boolean): void {
    if (!nuevoValor) {
      const dialogRef = this.dialog.open(ConfirmDialog, {
        width: '420px',
        data: {
          titulo: 'Desactivar proyecto',
          mensaje: `¿Seguro que quieres desactivar a ${proyecto.nombre}?`,
          textoConfirmar: 'Desactivar'
        } satisfies ConfirmDialogData
      });

      dialogRef.afterClosed().subscribe((confirmado) => {
        if (confirmado) {
          this.aplicarCambioEstado(proyecto, false);
        }
      });
      return;
    }

    this.aplicarCambioEstado(proyecto, true);
  }

  private aplicarCambioEstado(proyecto: ProyectoAdmin, nuevoValor: boolean): void {
    const accion = nuevoValor ? this.catalogosService.activarProyecto(proyecto.id) : this.catalogosService.desactivarProyecto(proyecto.id);

    accion.subscribe({
      next: () => {
        this.proyectos.update((lista) =>
          lista.map((p) => (p.id === proyecto.id ? { ...p, activo: nuevoValor } : p))
        );
      },
      error: () => {
        this.errorMensaje.set(`No se pudo cambiar el estado de ${proyecto.nombre}.`);
      }
    });
  }

  protected urlLogo(rutaRelativa: string | null): string | null {
    return this.catalogosService.urlArchivo(rutaRelativa);
  }

  protected obtenerIniciales(nombre: string): string {
    if (!nombre) return '';

    const limpio = nombre.trim();
    if (limpio.length === 0) return '';

    if (limpio.length >= 2) {
      const primera = limpio[0];
      const segunda = limpio[1];

      if (primera.toLowerCase() === segunda.toLowerCase()) {
        const tercera = limpio.length >= 3 ? limpio[2] : '';
        return (primera + tercera).toUpperCase();
      }

      return (primera + segunda).toUpperCase();
    }

    return limpio[0].toUpperCase();
  }
}