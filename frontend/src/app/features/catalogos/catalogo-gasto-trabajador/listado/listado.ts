import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe } from '@angular/common';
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
import { CatalogoGastoTrabajadorAdmin } from '../../../../core/models/catalogo.models';
import { ConfirmDialog, ConfirmDialogData } from '../../../../shared/confirm-dialog/confirm-dialog';
import { CatalogoGastoTrabajadorDialog, CatalogoGastoTrabajadorDialogData } from '../../../../shared/catalogo-gasto-trabajador-dialog/catalogo-gasto-trabajador-dialog';

@Component({
  selector: 'app-catalogo-gasto-trabajador-listado',
  imports: [
    ReactiveFormsModule,
    DecimalPipe,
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
export class CatalogoGastoTrabajadorListado implements OnInit {
  private readonly catalogosService = inject(CatalogosService);
  private readonly dialog = inject(MatDialog);

  protected readonly columnas = ['id', 'usuario', 'tipoDeGasto', 'proyecto', 'monto', 'acciones'];
  protected readonly registros = signal<CatalogoGastoTrabajadorAdmin[]>([]);
  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly orden = signal<Sort>({ active: '', direction: '' });

  protected readonly paginaActual = signal(0);
  protected readonly tamanoPagina = 21;

  protected readonly busquedaControl = new FormControl('', { nonNullable: true });
  private readonly busqueda = toSignal(this.busquedaControl.valueChanges, { initialValue: '' });

  private readonly registrosFiltrados = computed(() => {
    const texto = this.busqueda().trim().toLowerCase();
    if (!texto) {
      return this.registros();
    }
    return this.registros().filter((r) =>
      r.usuario.toLowerCase().includes(texto) ||
      r.tipoDeGasto.toLowerCase().includes(texto) ||
      r.proyecto.toLowerCase().includes(texto)
    );
  });

  protected readonly registrosOrdenados = computed(() => {
    const { active, direction } = this.orden();
    const lista = [...this.registrosFiltrados()];
    if (!active || !direction) {
      return lista;
    }
    const factor = direction === 'asc' ? 1 : -1;
    return lista.sort((a, b) => {
      const valorA = a[active as keyof CatalogoGastoTrabajadorAdmin];
      const valorB = b[active as keyof CatalogoGastoTrabajadorAdmin];
      if (valorA == null || valorB == null) {
        return 0;
      }
      if (typeof valorA === 'number' && typeof valorB === 'number') {
        return (valorA - valorB) * factor;
      }
      return String(valorA).localeCompare(String(valorB)) * factor;
    });
  });

  protected readonly registrosPaginados = computed(() => {
    const inicio = this.paginaActual() * this.tamanoPagina;
    return this.registrosOrdenados().slice(inicio, inicio + this.tamanoPagina);
  });

  ngOnInit(): void {
    this.cargarRegistros();
    this.busquedaControl.valueChanges.subscribe(() => this.paginaActual.set(0));
  }

  protected cargarRegistros(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);

    this.catalogosService.listarCatalogoGastoTrabajador().subscribe({
      next: (registros) => {
        this.registros.set(registros);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar el listado de gastos por trabajador.');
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

  protected nuevoRegistro(): void {
    const dialogRef = this.dialog.open(CatalogoGastoTrabajadorDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: {} satisfies CatalogoGastoTrabajadorDialogData
    });

    dialogRef.afterClosed().subscribe((guardado) => {
      if (guardado) {
        this.cargarRegistros();
      }
    });
  }

  protected editarRegistro(registro: CatalogoGastoTrabajadorAdmin): void {
    const dialogRef = this.dialog.open(CatalogoGastoTrabajadorDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: { registroId: registro.id } satisfies CatalogoGastoTrabajadorDialogData
    });

    dialogRef.afterClosed().subscribe((guardado) => {
      if (guardado) {
        this.cargarRegistros();
      }
    });
  }

  protected eliminarRegistro(registro: CatalogoGastoTrabajadorAdmin): void {
    const dialogRef = this.dialog.open(ConfirmDialog, {
      width: '420px',
      data: {
        titulo: 'Eliminar registro',
        mensaje: `¿Seguro que quieres eliminar la asignación de ${registro.usuario} (${registro.tipoDeGasto})? Esta acción no se puede deshacer.`,
        textoConfirmar: 'Eliminar'
      } satisfies ConfirmDialogData
    });

    dialogRef.afterClosed().subscribe((confirmado) => {
      if (confirmado) {
        this.aplicarEliminacion(registro);
      }
    });
  }

  private aplicarEliminacion(registro: CatalogoGastoTrabajadorAdmin): void {
    this.catalogosService.eliminarCatalogoGastoTrabajador(registro.id).subscribe({
      next: () => {
        this.registros.update((lista) => lista.filter((r) => r.id !== registro.id));
      },
      error: () => {
        this.errorMensaje.set(`No se pudo eliminar el registro de ${registro.usuario}.`);
      }
    });
  }
}
