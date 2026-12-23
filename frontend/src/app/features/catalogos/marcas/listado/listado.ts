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
import { MarcaAdmin } from '../../../../core/models/catalogo.models';
import { ConfirmDialog, ConfirmDialogData } from '../../../../shared/confirm-dialog/confirm-dialog';
import { MarcaDialog, MarcaDialogData } from '../../../../shared/marca-dialog/marca-dialog';

@Component({
  selector: 'app-marcas-listado',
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
export class MarcasListado implements OnInit {
  private readonly catalogosService = inject(CatalogosService);
  private readonly dialog = inject(MatDialog);

  protected readonly columnas = ['id', 'nombre', 'nombreCorto', 'rfc', 'compania', 'activo', 'acciones'];
  protected readonly marcas = signal<MarcaAdmin[]>([]);
  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly orden = signal<Sort>({ active: '', direction: '' });

  protected readonly paginaActual = signal(0);
  protected readonly tamanoPagina = 21;

  protected readonly busquedaControl = new FormControl('', { nonNullable: true });
  private readonly busqueda = toSignal(this.busquedaControl.valueChanges, { initialValue: '' });

  private readonly marcasFiltradas = computed(() => {
    const texto = this.busqueda().trim().toLowerCase();
    if (!texto) {
      return this.marcas();
    }
    return this.marcas().filter((m) =>
      m.nombre.toLowerCase().includes(texto) ||
      m.nombreCorto.toLowerCase().includes(texto) ||
      m.rfc.toLowerCase().includes(texto) ||
      m.compania.toLowerCase().includes(texto)
    );
  });

  protected readonly marcasOrdenadas = computed(() => {
    const { active, direction } = this.orden();
    const lista = [...this.marcasFiltradas()];
    if (!active || !direction) {
      return lista;
    }
    const factor = direction === 'asc' ? 1 : -1;
    return lista.sort((a, b) => {
      const valorA = a[active as keyof MarcaAdmin];
      const valorB = b[active as keyof MarcaAdmin];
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

  protected readonly marcasPaginadas = computed(() => {
    const inicio = this.paginaActual() * this.tamanoPagina;
    return this.marcasOrdenadas().slice(inicio, inicio + this.tamanoPagina);
  });

  ngOnInit(): void {
    this.cargarMarcas();
    this.busquedaControl.valueChanges.subscribe(() => this.paginaActual.set(0));
  }

  protected cargarMarcas(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);

    this.catalogosService.listarMarcasAdmin().subscribe({
      next: (marcas) => {
        this.marcas.set(marcas);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar el listado de marcas.');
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

  protected nuevaMarca(): void {
    const dialogRef = this.dialog.open(MarcaDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: {} satisfies MarcaDialogData
    });

    dialogRef.afterClosed().subscribe((guardado) => {
      if (guardado) {
        this.cargarMarcas();
      }
    });
  }

  protected editarMarca(marca: MarcaAdmin): void {
    const dialogRef = this.dialog.open(MarcaDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: { marcaId: marca.id } satisfies MarcaDialogData
    });

    dialogRef.afterClosed().subscribe((guardado) => {
      if (guardado) {
        this.cargarMarcas();
      }
    });
  }

  protected cambiarEstado(marca: MarcaAdmin, nuevoValor: boolean): void {
    if (!nuevoValor) {
      const dialogRef = this.dialog.open(ConfirmDialog, {
        width: '420px',
        data: {
          titulo: 'Desactivar marca',
          mensaje: `¿Seguro que quieres desactivar a ${marca.nombre}?`,
          textoConfirmar: 'Desactivar'
        } satisfies ConfirmDialogData
      });

      dialogRef.afterClosed().subscribe((confirmado) => {
        if (confirmado) {
          this.aplicarCambioEstado(marca, false);
        }
      });
      return;
    }

    this.aplicarCambioEstado(marca, true);
  }

  private aplicarCambioEstado(marca: MarcaAdmin, nuevoValor: boolean): void {
    const accion = nuevoValor ? this.catalogosService.activarMarca(marca.id) : this.catalogosService.desactivarMarca(marca.id);

    accion.subscribe({
      next: () => {
        this.marcas.update((lista) =>
          lista.map((m) => (m.id === marca.id ? { ...m, activo: nuevoValor } : m))
        );
      },
      error: () => {
        this.errorMensaje.set(`No se pudo cambiar el estado de ${marca.nombre}.`);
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