// ============================================================
// NUEVO ARCHIVO: src/app/features/catalogos/aprobador-marcas/listado/listado.ts
// ============================================================

import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { CatalogosService } from '../../../../core/services/catalogos';
import { AprobadorMarcaAdmin, MarcaCatalogo } from '../../../../core/models/catalogo.models';
import { ConfirmDialog, ConfirmDialogData } from '../../../../shared/confirm-dialog/confirm-dialog';
import { AprobadorMarcaDialog, AprobadorMarcaDialogData } from '../../../../shared/aprobador-marca-dialog/aprobador-marca-dialog';

@Component({
  selector: 'app-aprobador-marcas-listado',
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatButtonModule,
    MatProgressSpinnerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDialogModule,
    MatIconModule,
    MatTooltipModule
  ],
  templateUrl: './listado.html',
  styleUrl: './listado.scss'
})
export class AprobadorMarcasListado implements OnInit {
  private readonly catalogosService = inject(CatalogosService);
  private readonly dialog = inject(MatDialog);

  protected readonly columnas = ['id', 'usuario', 'rol', 'marca', 'fechaCreacion', 'acciones'];
  protected readonly registros = signal<AprobadorMarcaAdmin[]>([]);
  protected readonly marcas = signal<MarcaCatalogo[]>([]);
  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly orden = signal<Sort>({ active: '', direction: '' });

  protected readonly paginaActual = signal(0);
  protected readonly tamanoPagina = 21;

  protected readonly busquedaControl = new FormControl('', { nonNullable: true });
  private readonly busqueda = toSignal(this.busquedaControl.valueChanges, { initialValue: '' });

  protected readonly marcaFiltroControl = new FormControl<number | null>(null);
  private readonly marcaFiltro = toSignal(this.marcaFiltroControl.valueChanges, { initialValue: null });

  private readonly registrosFiltrados = computed(() => {
    const texto = this.busqueda().trim().toLowerCase();
    const marcaId = this.marcaFiltro();

    return this.registros().filter((a) => {
      const coincideMarca = marcaId == null || a.marcaId === marcaId;
      if (!coincideMarca) {
        return false;
      }
      if (!texto) {
        return true;
      }
      return (
        a.usuario.toLowerCase().includes(texto) ||
        a.rol.toLowerCase().includes(texto) ||
        a.marca.toLowerCase().includes(texto)
      );
    });
  });

  protected readonly registrosOrdenados = computed(() => {
    const { active, direction } = this.orden();
    const lista = [...this.registrosFiltrados()];
    if (!active || !direction) {
      return lista;
    }
    const factor = direction === 'asc' ? 1 : -1;
    return lista.sort((a, b) => {
      const valorA = a[active as keyof AprobadorMarcaAdmin];
      const valorB = b[active as keyof AprobadorMarcaAdmin];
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
    this.cargarMarcas();
    this.cargarAprobadorMarcas();
    this.busquedaControl.valueChanges.subscribe(() => this.paginaActual.set(0));
    this.marcaFiltroControl.valueChanges.subscribe(() => this.paginaActual.set(0));
  }

  private cargarMarcas(): void {
    this.catalogosService.listarMarcas().subscribe({
      next: (marcas) => this.marcas.set(marcas)
    });
  }

  protected cargarAprobadorMarcas(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);

    this.catalogosService.listarAprobadorMarcasAdmin().subscribe({
      next: (registros) => {
        this.registros.set(registros);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar el listado de aprobadores por marca.');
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

  protected nuevoAprobadorMarca(): void {
    const dialogRef = this.dialog.open(AprobadorMarcaDialog, {
      width: '560px',
      maxWidth: '95vw',
      data: {} satisfies AprobadorMarcaDialogData
    });

    dialogRef.afterClosed().subscribe((guardado) => {
      if (guardado) {
        this.cargarAprobadorMarcas();
      }
    });
  }

  protected eliminarAprobadorMarca(registro: AprobadorMarcaAdmin): void {
    const dialogRef = this.dialog.open(ConfirmDialog, {
      width: '420px',
      data: {
        titulo: 'Quitar aprobador',
        mensaje: `¿Seguro que quieres quitar a ${registro.usuario} como aprobador de ${registro.marca}?`,
        textoConfirmar: 'Quitar'
      } satisfies ConfirmDialogData
    });

    dialogRef.afterClosed().subscribe((confirmado) => {
      if (confirmado) {
        this.catalogosService.eliminarAprobadorMarca(registro.id).subscribe({
          next: () => {
            this.registros.update((lista) => lista.filter((r) => r.id !== registro.id));
          },
          error: () => {
            this.errorMensaje.set(`No se pudo quitar a ${registro.usuario} como aprobador de ${registro.marca}.`);
          }
        });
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
