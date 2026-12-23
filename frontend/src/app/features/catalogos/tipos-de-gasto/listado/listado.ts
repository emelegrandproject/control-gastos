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
import { TipoDeGastoAdmin } from '../../../../core/models/catalogo.models';
import { ConfirmDialog, ConfirmDialogData } from '../../../../shared/confirm-dialog/confirm-dialog';
import { TipoDeGastoDialog, TipoDeGastoDialogData } from '../../../../shared/tipo-de-gasto-dialog/tipo-de-gasto-dialog';

@Component({
  selector: 'app-tipos-de-gasto-listado',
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
export class TiposDeGastoListado implements OnInit {
  private readonly catalogosService = inject(CatalogosService);
  private readonly dialog = inject(MatDialog);

  protected readonly columnas = ['id', 'nombre', 'activo', 'acciones'];
  protected readonly tipos = signal<TipoDeGastoAdmin[]>([]);
  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly orden = signal<Sort>({ active: '', direction: '' });

  protected readonly paginaActual = signal(0);
  protected readonly tamanoPagina = 21;

  protected readonly busquedaControl = new FormControl('', { nonNullable: true });
  private readonly busqueda = toSignal(this.busquedaControl.valueChanges, { initialValue: '' });

  private readonly tiposFiltrados = computed(() => {
    const texto = this.busqueda().trim().toLowerCase();
    if (!texto) {
      return this.tipos();
    }
    return this.tipos().filter((t) => t.nombre.toLowerCase().includes(texto));
  });

  protected readonly tiposOrdenados = computed(() => {
    const { active, direction } = this.orden();
    const lista = [...this.tiposFiltrados()];
    if (!active || !direction) {
      return lista;
    }
    const factor = direction === 'asc' ? 1 : -1;
    return lista.sort((a, b) => {
      const valorA = a[active as keyof TipoDeGastoAdmin];
      const valorB = b[active as keyof TipoDeGastoAdmin];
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

  protected readonly tiposPaginados = computed(() => {
    const inicio = this.paginaActual() * this.tamanoPagina;
    return this.tiposOrdenados().slice(inicio, inicio + this.tamanoPagina);
  });

  ngOnInit(): void {
    this.cargarTipos();
    this.busquedaControl.valueChanges.subscribe(() => this.paginaActual.set(0));
  }

  protected cargarTipos(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);

    this.catalogosService.listarTiposDeGastoAdmin().subscribe({
      next: (tipos) => {
        this.tipos.set(tipos);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar el listado de tipos de gasto.');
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

  protected nuevoTipo(): void {
    const dialogRef = this.dialog.open(TipoDeGastoDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: {} satisfies TipoDeGastoDialogData
    });

    dialogRef.afterClosed().subscribe((guardado) => {
      if (guardado) {
        this.cargarTipos();
      }
    });
  }

  protected editarTipo(tipo: TipoDeGastoAdmin): void {
    const dialogRef = this.dialog.open(TipoDeGastoDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: { tipoDeGastoId: tipo.id } satisfies TipoDeGastoDialogData
    });

    dialogRef.afterClosed().subscribe((guardado) => {
      if (guardado) {
        this.cargarTipos();
      }
    });
  }

  protected cambiarEstado(tipo: TipoDeGastoAdmin, nuevoValor: boolean): void {
    if (!nuevoValor) {
      const dialogRef = this.dialog.open(ConfirmDialog, {
        width: '420px',
        data: {
          titulo: 'Desactivar tipo de gasto',
          mensaje: `¿Seguro que quieres desactivar ${tipo.nombre}?`,
          textoConfirmar: 'Desactivar'
        } satisfies ConfirmDialogData
      });

      dialogRef.afterClosed().subscribe((confirmado) => {
        if (confirmado) {
          this.aplicarCambioEstado(tipo, false);
        }
      });
      return;
    }

    this.aplicarCambioEstado(tipo, true);
  }

  private aplicarCambioEstado(tipo: TipoDeGastoAdmin, nuevoValor: boolean): void {
    const accion = nuevoValor ? this.catalogosService.activarTipoDeGasto(tipo.id) : this.catalogosService.desactivarTipoDeGasto(tipo.id);

    accion.subscribe({
      next: () => {
        this.tipos.update((lista) => lista.map((t) => (t.id === tipo.id ? { ...t, activo: nuevoValor } : t)));
      },
      error: () => {
        this.errorMensaje.set(`No se pudo cambiar el estado de ${tipo.nombre}.`);
      }
    });
  }
}
