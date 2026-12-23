import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatAutocompleteModule } from '@angular/material/autocomplete';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatSlideToggleModule, MatSlideToggle } from '@angular/material/slide-toggle';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { CatalogosService } from '../../../../core/services/catalogos';
import { CentroCostoAdmin } from '../../../../core/models/catalogo.models';
import { ConfirmDialog, ConfirmDialogData } from '../../../../shared/confirm-dialog/confirm-dialog';
import { CentroCostoDialog, CentroCostoDialogData } from '../../../../shared/centro-costo-dialog/centro-costo-dialog';
import { CentroCostoDetalleDialog, CentroCostoDetalleDialogData } from '../../../../shared/centro-costo-detalle-dialog/centro-costo-detalle-dialog';

@Component({
  selector: 'app-centros-costo-listado',
  imports: [
    CurrencyPipe,
    ReactiveFormsModule,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatButtonModule,
    MatProgressSpinnerModule,
    MatFormFieldModule,
    MatInputModule,
    MatAutocompleteModule,
    MatDialogModule,
    MatIconModule,
    MatTooltipModule,
    MatSlideToggleModule
  ],
  templateUrl: './listado.html',
  styleUrl: './listado.scss'
})
export class CentrosCostoListado implements OnInit {
  private readonly catalogosService = inject(CatalogosService);
  private readonly dialog = inject(MatDialog);

  protected readonly columnas = ['nombre', 'marca', 'proyecto', 'presupuestoTotal', 'tipoCiclo', 'activo', 'acciones'];
  protected readonly centros = signal<CentroCostoAdmin[]>([]);
  protected readonly cargando = signal(true);

  // Error al CARGAR el listado (oculta la tabla, porque no hay nada que mostrar)
  protected readonly errorMensaje = signal<string | null>(null);

  // Error al CAMBIAR DE ESTADO un centro ya cargado (NO debe ocultar la tabla,
  // solo se muestra como aviso encima de ella; se limpia solo tras unos segundos)
  protected readonly errorEstadoMensaje = signal<string | null>(null);
  private temporizadorErrorEstado: ReturnType<typeof setTimeout> | undefined;

  protected readonly orden = signal<Sort>({ active: '', direction: '' });

  protected readonly paginaActual = signal(0);
  protected readonly tamanoPagina = 21;

  protected readonly busquedaControl = new FormControl('', { nonNullable: true });
  private readonly busqueda = toSignal(this.busquedaControl.valueChanges, { initialValue: '' });

  protected readonly sugerencias = computed(() => {
    const texto = this.busqueda().trim().toLowerCase();
    if (!texto) {
      return [];
    }
    return this.centros()
      .filter((c) => c.nombre.toLowerCase().includes(texto) || c.marca.toLowerCase().includes(texto))
      .slice(0, 8);
  });

  private readonly centrosFiltrados = computed(() => {
    const texto = this.busqueda().trim().toLowerCase();
    if (!texto) {
      return this.centros();
    }
    return this.centros().filter(
      (c) => c.nombre.toLowerCase().includes(texto) || c.marca.toLowerCase().includes(texto)
    );
  });

  protected readonly centrosOrdenados = computed(() => {
    const { active, direction } = this.orden();
    const lista = [...this.centrosFiltrados()];
    if (!active || !direction) {
      return lista;
    }
    const factor = direction === 'asc' ? 1 : -1;
    return lista.sort((a, b) => {
      const valorA = a[active as keyof CentroCostoAdmin];
      const valorB = b[active as keyof CentroCostoAdmin];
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

  protected readonly centrosPaginados = computed(() => {
    const inicio = this.paginaActual() * this.tamanoPagina;
    return this.centrosOrdenados().slice(inicio, inicio + this.tamanoPagina);
  });

  ngOnInit(): void {
    this.cargarCentros();
    this.busquedaControl.valueChanges.subscribe(() => this.paginaActual.set(0));
  }

  protected cargarCentros(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);

    this.catalogosService.listarCentrosCostoAdmin().subscribe({
      next: (centros) => {
        this.centros.set(centros);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar el listado de centros de costo.');
        this.cargando.set(false);
      }
    });
  }

  protected nuevoCentroCosto(): void {
    const dialogRef = this.dialog.open(CentroCostoDialog, {
      width: '820px',
      maxWidth: '95vw',
      data: {} satisfies CentroCostoDialogData
    });

    dialogRef.afterClosed().subscribe((creado) => {
      if (creado) {
        this.cargarCentros();
      }
    });
  }

  protected verDetalle(centro: CentroCostoAdmin): void {
    this.dialog.open(CentroCostoDetalleDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: { centroCostoId: centro.id } satisfies CentroCostoDetalleDialogData
    });
  }

  protected editarCentroCosto(centro: CentroCostoAdmin): void {
    const dialogRef = this.dialog.open(CentroCostoDialog, {
      width: '820px',
      maxWidth: '95vw',
      data: { centroCostoId: centro.id } satisfies CentroCostoDialogData
    });

    dialogRef.afterClosed().subscribe((actualizado) => {
      if (actualizado) {
        this.cargarCentros();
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

  protected cambiarEstado(centro: CentroCostoAdmin, nuevoValor: boolean, toggleRef: MatSlideToggle): void {
    if (!nuevoValor) {
      const dialogRef = this.dialog.open(ConfirmDialog, {
        width: '420px',
        data: {
          titulo: 'Desactivar centro de costo',
          mensaje: `¿Seguro que quieres desactivar "${centro.nombre}"? Si tiene usuarios activos asignados, no se podrá desactivar.`,
          textoConfirmar: 'Desactivar'
        } satisfies ConfirmDialogData
      });

      dialogRef.afterClosed().subscribe((confirmado) => {
        if (confirmado) {
          this.aplicarCambioEstado(centro, false, toggleRef);
        } else {
          // El usuario canceló: el toggle del DOM ya se movió solo por el
          // (change) de Material. Lo regresamos a su valor real explícitamente.
          toggleRef.checked = centro.activo;
        }
      });
      return;
    }

    this.aplicarCambioEstado(centro, true, toggleRef);
  }

  private aplicarCambioEstado(centro: CentroCostoAdmin, nuevoValor: boolean, toggleRef: MatSlideToggle): void {
    const accion = nuevoValor
      ? this.catalogosService.activarCentroCosto(centro.id)
      : this.catalogosService.desactivarCentroCosto(centro.id);

    accion.subscribe({
      next: () => {
        this.centros.update((lista) =>
          lista.map((c) => (c.id === centro.id ? { ...c, activo: nuevoValor } : c))
        );
      },
      error: (err) => {
        // IMPORTANTE: no tocar errorMensaje aquí (ese oculta la tabla completa).
        // Mostramos el error en su propio aviso y regresamos el toggle a su
        // estado real explícitamente, porque Material no lo resincroniza
        // solo con [checked] cuando el cambio vino de una interacción del usuario.
        this.mostrarErrorEstado(
          err?.error?.mensaje ?? `No se pudo cambiar el estado de "${centro.nombre}".`
        );
        toggleRef.checked = centro.activo;
      }
    });
  }

  private mostrarErrorEstado(mensaje: string): void {
    this.errorEstadoMensaje.set(mensaje);
    if (this.temporizadorErrorEstado) {
      clearTimeout(this.temporizadorErrorEstado);
    }
    this.temporizadorErrorEstado = setTimeout(() => this.errorEstadoMensaje.set(null), 6000);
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
