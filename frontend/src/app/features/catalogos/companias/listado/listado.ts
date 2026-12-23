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
import { CompaniaAdmin } from '../../../../core/models/catalogo.models';
import { ConfirmDialog, ConfirmDialogData } from '../../../../shared/confirm-dialog/confirm-dialog';
import { CompaniaDialog, CompaniaDialogData } from '../../../../shared/compania-dialog/compania-dialog';

@Component({
  selector: 'app-companias-listado',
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
export class CompaniasListado implements OnInit {
  private readonly catalogosService = inject(CatalogosService);
  private readonly dialog = inject(MatDialog);

  protected readonly columnas = ['id', 'nombre', 'nombreCorto', 'rfc', 'actividad', 'activo', 'acciones'];
  protected readonly companias = signal<CompaniaAdmin[]>([]);
  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly orden = signal<Sort>({ active: '', direction: '' });

  protected readonly paginaActual = signal(0);
  protected readonly tamanoPagina = 21;

  protected readonly busquedaControl = new FormControl('', { nonNullable: true });
  private readonly busqueda = toSignal(this.busquedaControl.valueChanges, { initialValue: '' });

  private readonly companiasFiltradas = computed(() => {
    const texto = this.busqueda().trim().toLowerCase();
    if (!texto) {
      return this.companias();
    }
    return this.companias().filter((c) =>
      c.nombre.toLowerCase().includes(texto) ||
      c.nombreCorto.toLowerCase().includes(texto) ||
      c.rfc.toLowerCase().includes(texto)
    );
  });

  protected readonly companiasOrdenadas = computed(() => {
    const { active, direction } = this.orden();
    const lista = [...this.companiasFiltradas()];
    if (!active || !direction) {
      return lista;
    }
    const factor = direction === 'asc' ? 1 : -1;
    return lista.sort((a, b) => {
      const valorA = a[active as keyof CompaniaAdmin];
      const valorB = b[active as keyof CompaniaAdmin];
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

  protected readonly companiasPaginadas = computed(() => {
    const inicio = this.paginaActual() * this.tamanoPagina;
    return this.companiasOrdenadas().slice(inicio, inicio + this.tamanoPagina);
  });

  ngOnInit(): void {
    this.cargarCompanias();
    this.busquedaControl.valueChanges.subscribe(() => this.paginaActual.set(0));
  }

  protected cargarCompanias(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);

    this.catalogosService.listarCompaniasAdmin().subscribe({
      next: (companias) => {
        this.companias.set(companias);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar el listado de compañías.');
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

  protected nuevaCompania(): void {
    const dialogRef = this.dialog.open(CompaniaDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: {} satisfies CompaniaDialogData
    });

    dialogRef.afterClosed().subscribe((guardado) => {
      if (guardado) {
        this.cargarCompanias();
      }
    });
  }

  protected editarCompania(compania: CompaniaAdmin): void {
    const dialogRef = this.dialog.open(CompaniaDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: { companiaId: compania.id } satisfies CompaniaDialogData
    });

    dialogRef.afterClosed().subscribe((guardado) => {
      if (guardado) {
        this.cargarCompanias();
      }
    });
  }

  protected cambiarEstado(compania: CompaniaAdmin, nuevoValor: boolean): void {
    if (!nuevoValor) {
      const dialogRef = this.dialog.open(ConfirmDialog, {
        width: '420px',
        data: {
          titulo: 'Desactivar compañía',
          mensaje: `¿Seguro que quieres desactivar a ${compania.nombre}?`,
          textoConfirmar: 'Desactivar'
        } satisfies ConfirmDialogData
      });

      dialogRef.afterClosed().subscribe((confirmado) => {
        if (confirmado) {
          this.aplicarCambioEstado(compania, false);
        }
      });
      return;
    }

    this.aplicarCambioEstado(compania, true);
  }

  private aplicarCambioEstado(compania: CompaniaAdmin, nuevoValor: boolean): void {
    const accion = nuevoValor ? this.catalogosService.activarCompania(compania.id) : this.catalogosService.desactivarCompania(compania.id);

    accion.subscribe({
      next: () => {
        this.companias.update((lista) =>
          lista.map((c) => (c.id === compania.id ? { ...c, activo: nuevoValor } : c))
        );
      },
      error: () => {
        this.errorMensaje.set(`No se pudo cambiar el estado de ${compania.nombre}.`);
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