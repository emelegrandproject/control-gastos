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
import { MarcaAdmin } from '../../core/models/catalogo.models';

export interface ProyectoDialogData {
  proyectoId?: number;
}

const MAX_FILAS = 11;

@Component({
  selector: 'app-proyecto-dialog',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, MatProgressSpinnerModule, MatTooltipModule],
  templateUrl: './proyecto-dialog.html',
  styleUrl: './proyecto-dialog.scss'
})
export class ProyectoDialog implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly catalogosService = inject(CatalogosService);
  private readonly dialogRef = inject(MatDialogRef<ProyectoDialog>);
  protected readonly data = inject<ProyectoDialogData>(MAT_DIALOG_DATA);

  protected readonly esEdicion = this.data.proyectoId != null;

  protected readonly marcas = signal<MarcaAdmin[]>([]);
  protected readonly cargando = signal(true);
  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly seCreoAlgo = signal(false);

  protected readonly formulario = this.fb.nonNullable.group({
    nombre: ['', [Validators.required]],
    notificacion: ['', [Validators.email]],
    marcaId: new FormControl<number | null>(null, [Validators.required])
  });

  protected readonly filas = this.fb.array ([this.crearFilaVacia()]);
  protected readonly formularioMultiple = this.fb.group({ filas: this.filas });

  private crearFilaVacia() {
    return this.fb.nonNullable.group({
      nombre: ['', [Validators.required]],
      notificacion: ['', [Validators.email]],
      marcaId: new FormControl<number | null>(null, [Validators.required])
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
    this.catalogosService.listarMarcasAdmin().subscribe({
      next: (marcas) => {
        this.marcas.set(marcas);

        if (!this.esEdicion) {
          this.cargando.set(false);
          return;
        }

        this.catalogosService.listarProyectosAdmin().subscribe({
          next: (proyectos) => {
            const proyecto = proyectos.find((p) => p.id === this.data.proyectoId);
            if (!proyecto) {
              this.errorMensaje.set('No se encontró el proyecto.');
              this.cargando.set(false);
              return;
            }

            this.formulario.patchValue({
              nombre: proyecto.nombre,
              notificacion: proyecto.notificacion ?? '',
              marcaId: proyecto.marcaId
            });
            this.cargando.set(false);
          },
          error: () => {
            this.errorMensaje.set('No se pudo cargar la información del proyecto.');
            this.cargando.set(false);
          }
        });
      },
      error: () => {
        this.errorMensaje.set('No se pudieron cargar las marcas.');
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
    const payload = {
      nombre: valores.nombre,
      notificacion: valores.notificacion || null,
      marcaId: valores.marcaId!
    };

    this.catalogosService.actualizarProyecto(this.data.proyectoId!, payload).subscribe({
      next: () => {
        this.guardando.set(false);
        this.dialogRef.close(true);
      },
      error: (err) => {
        this.guardando.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo guardar el proyecto.');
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
      const payload = {
        nombre: valores.nombre,
        notificacion: valores.notificacion || null,
        marcaId: valores.marcaId!,
      };
      try {
        await firstValueFrom(this.catalogosService.crearProyecto(payload));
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
