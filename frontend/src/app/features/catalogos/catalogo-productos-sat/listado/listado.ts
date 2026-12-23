// ============================================================
// REEMPLAZA: el listado.ts de catalogo-productos-sat
// ============================================================
//
// Cambios de esta entrega (16 dic 2026):
// - Se agrega el mismo offcanvas lateral (mat-sidenav modo "side", sin
//   backdrop) que ya tienen usuarios/listado, mi-transaccion y
//   transacciones-admin: la tabla sigue viva/manipulable con el panel
//   abierto, con botón de expandir a pantalla completa y botón de cerrar.
// - Las 2 acciones que antes abrían un MatDialog (+ Nueva clave de
//   producto, Editar) ahora abren ese mismo panel lateral, en un
//   "sub-modo" distinto (panelModo: 'editar' | 'alta'):
//     - 'editar' → <app-catalogo-producto-sat-formulario modo="edicion">
//     - 'alta'   → <app-catalogo-producto-sat-formulario modo="alta">
//   (no hay sub-modo 'detalle': esta pantalla nunca tuvo "Ver detalle",
//   solo Editar y activar/desactivar).
// - El CatalogoProductoSATDialog (MatDialog) ya no se usa desde esta
//   pantalla y se deja de importar, pero su archivo no se elimina por si
//   algo más lo usa.
// - Todo lo demás (buscador, tabla, orden, paginador, activar/desactivar)
//   se conserva exactamente igual a la entrega anterior.
// ============================================================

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
import { MatSidenavModule } from '@angular/material/sidenav';
import { CatalogosService } from '../../../../core/services/catalogos';
import { CatalogoProductoSATAdmin } from '../../../../core/models/catalogo.models';
import { ConfirmDialog, ConfirmDialogData } from '../../../../shared/confirm-dialog/confirm-dialog';
import { CatalogoProductoSATFormulario } from '../../../../shared/catalogo-producto-sat-formulario/catalogo-producto-sat-formulario';

type PanelModo = 'editar' | 'alta' | null;

@Component({
  selector: 'app-catalogo-productos-sat-listado',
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
    MatTooltipModule,
    MatSidenavModule,
    CatalogoProductoSATFormulario
  ],
  templateUrl: './listado.html',
  styleUrl: './listado.scss'
})
export class CatalogoProductosSATListado implements OnInit {
  private readonly catalogosService = inject(CatalogosService);
  private readonly dialog = inject(MatDialog);

  protected readonly columnas = ['id', 'claveServicio', 'nombre', 'tipoDeGasto', 'activo', 'acciones'];
  protected readonly productos = signal<CatalogoProductoSATAdmin[]>([]);
  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly orden = signal<Sort>({ active: '', direction: '' });

  protected readonly paginaActual = signal(0);
  protected readonly tamanoPagina = 21;

  protected readonly busquedaControl = new FormControl('', { nonNullable: true });
  private readonly busqueda = toSignal(this.busquedaControl.valueChanges, { initialValue: '' });

  private readonly productosFiltrados = computed(() => {
    const texto = this.busqueda().trim().toLowerCase();
    if (!texto) {
      return this.productos();
    }
    return this.productos().filter((p) =>
      p.claveServicio.toLowerCase().includes(texto) ||
      p.nombre.toLowerCase().includes(texto) ||
      p.tipoDeGasto.toLowerCase().includes(texto)
    );
  });

  protected readonly productosOrdenados = computed(() => {
    const { active, direction } = this.orden();
    const lista = [...this.productosFiltrados()];
    if (!active || !direction) {
      return lista;
    }
    const factor = direction === 'asc' ? 1 : -1;
    return lista.sort((a, b) => {
      const valorA = a[active as keyof CatalogoProductoSATAdmin];
      const valorB = b[active as keyof CatalogoProductoSATAdmin];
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

  protected readonly productosPaginados = computed(() => {
    const inicio = this.paginaActual() * this.tamanoPagina;
    return this.productosOrdenados().slice(inicio, inicio + this.tamanoPagina);
  });

  // ===== Offcanvas lateral (mode="side", igual que usuarios/listado):
  // la tabla sigue viva/manipulable con el panel abierto. panelModo
  // decide qué contenido se muestra adentro. =====
  protected readonly offcanvasAbierto = signal(false);
  protected readonly panelExpandido = signal(false);
  protected readonly panelModo = signal<PanelModo>(null);
  protected readonly productoSeleccionadoId = signal<number | null>(null);

  protected readonly tituloPanel = computed(() => {
    switch (this.panelModo()) {
      case 'editar': return 'Editar producto SAT';
      case 'alta': return 'Nueva clave de producto';
      default: return '';
    }
  });

  ngOnInit(): void {
    this.cargarProductos();
    this.busquedaControl.valueChanges.subscribe(() => this.paginaActual.set(0));
  }

  protected cargarProductos(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);

    this.catalogosService.listarCatalogoProductosSATAdmin().subscribe({
      next: (productos) => {
        this.productos.set(productos);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar el listado de productos SAT.');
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

  protected nuevoProducto(): void {
    this.panelModo.set('alta');
    this.productoSeleccionadoId.set(null);
    this.panelExpandido.set(false);
    this.offcanvasAbierto.set(true);
  }

  protected editarProducto(producto: CatalogoProductoSATAdmin): void {
    this.panelModo.set('editar');
    this.productoSeleccionadoId.set(producto.id);
    this.panelExpandido.set(false);
    this.offcanvasAbierto.set(true);
  }

  protected cerrarOffcanvas(): void {
    this.offcanvasAbierto.set(false);
    this.panelExpandido.set(false);
    this.panelModo.set(null);
    this.productoSeleccionadoId.set(null);
  }

  protected alternarExpandido(): void {
    this.panelExpandido.update((v) => !v);
  }

  // Llamado por app-catalogo-producto-sat-formulario cuando se guardó
  // TODO con éxito (edición, o alta sin ninguna fila fallida): recarga
  // el listado y cierra el panel.
  protected onFormularioGuardado(): void {
    this.cargarProductos();
    this.cerrarOffcanvas();
  }

  // Llamado en alta múltiple cuando se creó al menos 1 fila pero otras
  // fallaron: recarga el listado SIN cerrar el panel, para que el
  // usuario siga corrigiendo las filas restantes.
  protected onFormularioRecargar(): void {
    this.cargarProductos();
  }

  protected cambiarEstado(producto: CatalogoProductoSATAdmin, nuevoValor: boolean): void {
    if (!nuevoValor) {
      const dialogRef = this.dialog.open(ConfirmDialog, {
        width: '420px',
        data: {
          titulo: 'Desactivar registro',
          mensaje: `¿Seguro que quieres desactivar ${producto.nombre}?`,
          textoConfirmar: 'Desactivar'
        } satisfies ConfirmDialogData
      });

      dialogRef.afterClosed().subscribe((confirmado) => {
        if (confirmado) {
          this.aplicarCambioEstado(producto, false);
        }
      });
      return;
    }

    this.aplicarCambioEstado(producto, true);
  }

  private aplicarCambioEstado(producto: CatalogoProductoSATAdmin, nuevoValor: boolean): void {
    const accion = nuevoValor
      ? this.catalogosService.activarCatalogoProductoSAT(producto.id)
      : this.catalogosService.desactivarCatalogoProductoSAT(producto.id);

    accion.subscribe({
      next: () => {
        this.productos.update((lista) => lista.map((p) => (p.id === producto.id ? { ...p, activo: nuevoValor } : p)));
      },
      error: () => {
        this.errorMensaje.set(`No se pudo cambiar el estado de ${producto.nombre}.`);
      }
    });
  }
}
