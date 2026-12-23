// ============================================================
// ARCHIVO NUEVO — crear en:
// src/app/shared/catalogo-producto-sat-formulario/catalogo-producto-sat-formulario.ts
// ============================================================
// Componente compartido, análogo a usuario-formulario.ts, usado dentro
// del offcanvas (mat-sidenav) de catalogo-productos-sat/listado. Maneja
// los 2 modos que ya tenía el diálogo original:
// - modo="edicion": 1 solo registro (formulario simple).
// - modo="alta": captura múltiple (FormArray, hasta 11 filas), igual
//   que el diálogo original — se mantiene porque el usuario pidió
//   conservar ese comportamiento.
//
// Fix de nombres de campo (16 dic 2026, mismo fix ya entregado en el
// diálogo): el payload que se manda al backend usa la llave
// "claveProductoServicio" (no "claveServicio"), para que coincida con
// CrearCatalogoProductoSATRequest.ClaveProductoServicio /
// ActualizarCatalogoProductoSATRequest.ClaveProductoServicio. El nombre
// del FormControl se deja como "claveServicio" (nombre interno del
// formulario, no se envía tal cual).
// ============================================================

import { Component, EventEmitter, Input, OnChanges, Output, inject, signal } from '@angular/core';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { firstValueFrom } from 'rxjs';
import { CatalogosService } from '../../core/services/catalogos';
import { TipoDeGastoCatalogo } from '../../core/models/catalogo.models';

export type ModoCatalogoProductoSATFormulario = 'alta' | 'edicion';

const MAX_FILAS = 11;

@Component({
  selector: 'app-catalogo-producto-sat-formulario',
  imports: [ReactiveFormsModule, MatSelectModule, MatButtonModule, MatIconModule, MatProgressSpinnerModule, MatTooltipModule],
  templateUrl: './catalogo-producto-sat-formulario.html',
  styleUrl: './catalogo-producto-sat-formulario.scss'
})
export class CatalogoProductoSATFormulario implements OnChanges {
  private readonly fb = inject(FormBuilder);
  private readonly catalogosService = inject(CatalogosService);

  @Input({ required: true }) modo!: ModoCatalogoProductoSATFormulario;
  // Solo se usa en modo 'edicion'.
  @Input() productoId?: number;

  // Emitido cuando se guarda con éxito TODO lo pendiente (edición, o alta
  // sin ninguna fila fallida) — el padre recarga el listado y CIERRA el panel.
  @Output() guardado = new EventEmitter<void>();
  // Emitido en alta múltiple cuando se creó al menos 1 fila pero otras
  // fallaron — el padre recarga el listado SIN cerrar el panel, para que
  // el usuario siga corrigiendo las filas restantes.
  @Output() recargar = new EventEmitter<void>();
  @Output() cancelado = new EventEmitter<void>();

  protected readonly esAlta = () => this.modo === 'alta';

  protected readonly cargando = signal(true);
  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);
  // Errores por fila en alta múltiple (modo 'alta'), para mostrar cada
  // clave en negritas seguida de su mensaje, en vez de un string plano
  // concatenado. Se deja vacío en modo 'edicion' (ese caso usa
  // errorMensaje directo).
  protected readonly erroresPorFila = signal<{ clave: string; mensaje: string }[]>([]);
  protected readonly seCreoAlgo = signal(false);
  protected readonly tiposDeGasto = signal<TipoDeGastoCatalogo[]>([]);

  // ===== Modo edición: 1 solo registro =====
  protected readonly formulario = this.fb.nonNullable.group({
    claveServicio: ['', [Validators.required]],
    nombre: ['', [Validators.required]],
    tipoDeGastoId: new FormControl<number | null>(null, [Validators.required])
  });

  // ===== Modo alta: hasta 11 filas =====
  protected readonly filas = this.fb.array([this.crearFilaVacia()]);
  protected readonly formularioMultiple = this.fb.group({ filas: this.filas });

  private crearFilaVacia() {
    return this.fb.nonNullable.group({
      claveServicio: ['', [Validators.required]],
      nombre: ['', [Validators.required]],
      tipoDeGastoId: new FormControl<number | null>(null, [Validators.required])
    });
  }

  protected agregarFila(): void {
    if (this.filas.length >= MAX_FILAS) {
      return;
    }
    this.filas.push(this.crearFilaVacia());
  }

  protected eliminarFila(indice: number): void {
    if (this.filas.length <= 1) {
      return;
    }
    this.filas.removeAt(indice);
  }

  private cascadaConfigurada = false;

  ngOnChanges(): void {
    if (!this.cascadaConfigurada) {
      this.cascadaConfigurada = true;
    }

    this.errorMensaje.set(null);
    this.erroresPorFila.set([]);

    if (this.modo === 'alta') {
      this.cargarTiposDeGastoAlta();
    } else if (this.productoId != null) {
      this.cargarDatosEdicion(this.productoId);
    }
  }

  private cargarTiposDeGastoAlta(): void {
    this.cargando.set(true);
    this.catalogosService.listarTiposDeGasto().subscribe({
      next: (tipos) => {
        this.tiposDeGasto.set(tipos);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudieron cargar los tipos de gasto.');
        this.cargando.set(false);
      }
    });
  }

  private cargarDatosEdicion(productoId: number): void {
    this.cargando.set(true);

    this.catalogosService.listarTiposDeGasto().subscribe({
      next: (tipos) => {
        this.tiposDeGasto.set(tipos);

        this.catalogosService.listarCatalogoProductosSATAdmin().subscribe({
          next: (productos) => {
            const producto = productos.find((p) => p.id === productoId);
            if (!producto) {
              this.errorMensaje.set('No se encontró el registro.');
              this.cargando.set(false);
              return;
            }

            this.formulario.patchValue({
              claveServicio: producto.claveServicio,
              nombre: producto.nombre,
              tipoDeGastoId: producto.tipoDeGastoId
            });
            this.cargando.set(false);
          },
          error: () => {
            this.errorMensaje.set('No se pudo cargar la información del registro.');
            this.cargando.set(false);
          }
        });
      },
      error: () => {
        this.errorMensaje.set('No se pudieron cargar los tipos de gasto.');
        this.cargando.set(false);
      }
    });
  }

  protected guardar(): void {
    if (this.modo === 'edicion') {
      this.guardarEdicion();
    } else {
      this.guardarVarios();
    }
  }

  private guardarEdicion(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    this.errorMensaje.set(null);
    this.guardando.set(true);

    const valores = this.formulario.getRawValue();
    const payload = {
      claveProductoServicio: valores.claveServicio,
      nombre: valores.nombre,
      tipoDeGastoId: valores.tipoDeGastoId!
    };

    this.catalogosService.actualizarCatalogoProductoSAT(this.productoId!, payload).subscribe({
      next: () => {
        this.guardando.set(false);
        this.guardado.emit();
      },
      error: (err) => {
        this.guardando.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo guardar el registro.');
      }
    });
  }

  private async guardarVarios(): Promise<void> {
    let hayInvalida = false;
    this.filas.controls.forEach((fila) => {
      if (fila.invalid) {
        fila.markAllAsTouched();
        hayInvalida = true;
      }
    });
    if (hayInvalida) {
      return;
    }

    this.errorMensaje.set(null);
    this.erroresPorFila.set([]);
    this.guardando.set(true);

    const resultados: { exito: boolean; clave: string; error?: string }[] = [];

    for (const fila of this.filas.controls) {
      const valores = fila.getRawValue();
      const payload = {
        claveProductoServicio: valores.claveServicio,
        nombre: valores.nombre,
        tipoDeGastoId: valores.tipoDeGastoId!,
      };
      try {
        await firstValueFrom(this.catalogosService.crearCatalogoProductoSAT(payload));
        resultados.push({ exito: true, clave: valores.claveServicio });
        this.seCreoAlgo.set(true);
      } catch (err: any) {
        resultados.push({
          exito: false,
          clave: valores.claveServicio,
          error: err?.error?.mensaje ?? 'No se pudo guardar.'
        });
      }
    }

    this.guardando.set(false);

    const fallidas = resultados.filter((r) => !r.exito).length;

    if (fallidas === 0) {
      this.guardado.emit();
      return;
    }

    for (let i = resultados.length - 1; i >= 0; i--) {
      if (resultados[i].exito) {
        this.filas.removeAt(i);
      }
    }

    const creados = resultados.length - fallidas;

    // Cada fila fallida se muestra como "La clave de servicio: <clave>"
    // en negritas seguida de su mensaje de error, en vez de un string
    // plano concatenado.
    this.erroresPorFila.set(
      resultados
        .filter((r) => !r.exito)
        .map((r) => ({ clave: r.clave, mensaje: r.error! }))
    );

    this.errorMensaje.set(
      creados > 0
        ? `Se guardaron ${creados} de ${resultados.length}. Verifica la información de los registros restantes.`
        : 'No se pudo guardar, verifica la información.'
    );

    // Se creó al menos una fila, pero quedan otras con error: el listado
    // de fondo se actualiza en vivo, sin cerrar el panel, para que el
    // usuario corrija las filas restantes.
    if (creados > 0) {
      this.recargar.emit();
    }
  }

  protected cancelar(): void {
    this.cancelado.emit();
  }
}
