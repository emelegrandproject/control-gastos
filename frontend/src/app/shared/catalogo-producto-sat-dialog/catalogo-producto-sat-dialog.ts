import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { firstValueFrom } from 'rxjs';
import { CatalogosService } from '../../core/services/catalogos';
import { TipoDeGastoCatalogo } from '../../core/models/catalogo.models';

export interface CatalogoProductoSATDialogData {
  productoId?: number;
}

const MAX_FILAS = 11;

@Component({
  selector: 'app-catalogo-producto-sat-dialog',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, MatProgressSpinnerModule, MatTooltipModule],
  templateUrl: './catalogo-producto-sat-dialog.html',
  styleUrl: './catalogo-producto-sat-dialog.scss'
})
export class CatalogoProductoSATDialog implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly catalogosService = inject(CatalogosService);
  private readonly dialogRef = inject(MatDialogRef<CatalogoProductoSATDialog>);
  protected readonly data = inject<CatalogoProductoSATDialogData>(MAT_DIALOG_DATA);

  protected readonly esEdicion = this.data.productoId != null;

  protected readonly cargando = signal(true);
  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly seCreoAlgo = signal(false);
  protected readonly tiposDeGasto = signal<TipoDeGastoCatalogo[]>([]);

  protected readonly formulario = this.fb.nonNullable.group({
    claveServicio: ['', [Validators.required]],
    nombre: ['', [Validators.required]],
    tipoDeGastoId: new FormControl<number | null>(null, [Validators.required])
  });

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

  ngOnInit(): void {
    this.catalogosService.listarTiposDeGasto().subscribe({
      next: (tipos) => {
        this.tiposDeGasto.set(tipos);

        if (!this.esEdicion) {
          this.cargando.set(false);
          return;
        }

        this.catalogosService.listarCatalogoProductosSATAdmin().subscribe({
          next: (productos) => {
            const producto = productos.find((p) => p.id === this.data.productoId);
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

  protected cancelar(): void {
    this.dialogRef.close(this.seCreoAlgo());
  }

  protected guardar(): void {
    if (this.esEdicion) {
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
    // Fix 16 dic 2026: el backend espera "claveProductoServicio" en el
    // payload (ActualizarCatalogoProductoSATRequest.ClaveProductoServicio),
    // no "claveServicio". El nombre del control del formulario se deja
    // igual (claveServicio); solo cambia la llave que se manda al backend.
    const payload = {
      claveProductoServicio: valores.claveServicio,
      nombre: valores.nombre,
      tipoDeGastoId: valores.tipoDeGastoId!
    };

    this.catalogosService.actualizarCatalogoProductoSAT(this.data.productoId!, payload).subscribe({
      next: () => {
        this.guardando.set(false);
        this.dialogRef.close(true);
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
    this.guardando.set(true);

    const resultados: { exito: boolean; error?: string }[] = [];

    for (const fila of this.filas.controls) {
      const valores = fila.getRawValue();
      // Fix 16 dic 2026: mismo cambio de llave que en guardarEdicion(), para
      // que CrearCatalogoProductoSATRequest.ClaveProductoServicio reciba el
      // valor correctamente.
      const payload = {
        claveProductoServicio: valores.claveServicio,
        nombre: valores.nombre,
        tipoDeGastoId: valores.tipoDeGastoId!,
      };
      try {
        await firstValueFrom(this.catalogosService.crearCatalogoProductoSAT(payload));
        resultados.push({ exito: true });
        this.seCreoAlgo.set(true);
      } catch (err: any) {
        resultados.push({ exito: false, error: err?.error?.mensaje ?? 'No se pudo guardar.' });
      }
    }

    this.guardando.set(false);

    const fallidas = resultados.filter((r) => !r.exito).length;

    if (fallidas === 0) {
      this.dialogRef.close(true);
      return;
    }

    for (let i = resultados.length - 1; i >= 0; i--) {
      if (resultados[i].exito) {
        this.filas.removeAt(i);
      }
    }

    const creados = resultados.length - fallidas;
    const mensajesError = resultados
      .filter((r) => !r.exito)
      .map((r, idx) => `Fila ${idx + 1}: ${r.error}`)
      .join(' ');

    this.errorMensaje.set(
      creados > 0
        ? `Se guardaron ${creados} de ${resultados.length}. Revisa las filas restantes: ${mensajesError}`
        : `No se pudo guardar ningún registro: ${mensajesError}`
    );
  }
}
