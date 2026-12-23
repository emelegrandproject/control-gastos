import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { firstValueFrom } from 'rxjs';
import { CatalogosService } from '../../core/services/catalogos';

const EXTENSIONES_PERMITIDAS = ['.png', '.jpg', '.jpeg', '.svg', '.webp'];
const TAMANO_MAXIMO_BYTES = 1 * 1024 * 1024; // 1 MB

export interface BancoDialogData {
  bancoId?: number;
}

const MAX_FILAS = 11;

@Component({
  selector: 'app-banco-dialog',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, MatProgressSpinnerModule, MatTooltipModule],
  templateUrl: './banco-dialog.html',
  styleUrl: './banco-dialog.scss'
})
export class BancoDialog implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly catalogosService = inject(CatalogosService);
  private readonly dialogRef = inject(MatDialogRef<BancoDialog>);
  protected readonly data = inject<BancoDialogData>(MAT_DIALOG_DATA);

  protected readonly esEdicion = this.data.bancoId != null;

  protected readonly cargando = signal(this.esEdicion);
  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly seCreoAlgo = signal(false);

  private readonly logoUrlRelativa = signal<string | null>(null);
  protected readonly logoUrlActual = () => this.catalogosService.urlArchivo(this.logoUrlRelativa());
  protected readonly subiendoLogo = signal(false);
  protected readonly errorLogo = signal<string | null>(null);

  protected readonly formulario = this.fb.nonNullable.group({
    nombre: ['', [Validators.required]]
  });

  protected readonly filas = this.fb.array([this.crearFilaVacia()]);
  protected readonly formularioMultiple = this.fb.group({ filas: this.filas });

  private crearFilaVacia() {
    return this.fb.nonNullable.group({
      nombre: ['', [Validators.required]]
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
    if (!this.esEdicion) {
      return;
    }

    this.catalogosService.listarBancosAdmin().subscribe({
      next: (bancos) => {
        const banco = bancos.find((b) => b.id === this.data.bancoId);
        if (!banco) {
          this.errorMensaje.set('No se encontró el banco.');
          this.cargando.set(false);
          return;
        }

        this.formulario.patchValue({ nombre: banco.nombre });
        this.logoUrlRelativa.set(banco.logoUrl);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar la información del banco.');
        this.cargando.set(false);
      }
    });
  }

  protected seleccionarLogo(evento: Event): void {
    const input = evento.target as HTMLInputElement;
    const archivo = input.files?.[0];
    input.value = '';

    if (!archivo) {
      return;
    }

    const extension = archivo.name.substring(archivo.name.lastIndexOf('.')).toLowerCase();
    if (!EXTENSIONES_PERMITIDAS.includes(extension)) {
      this.errorLogo.set('Formato no permitido. Usa PNG, JPG, SVG o WEBP.');
      return;
    }

    if (archivo.size > TAMANO_MAXIMO_BYTES) {
      this.errorLogo.set('El logo no puede pesar más de 1 MB.');
      return;
    }

    this.errorLogo.set(null);
    this.subiendoLogo.set(true);

    this.catalogosService.subirLogoBanco(archivo).subscribe({
      next: ({ url }) => {
        this.catalogosService.asignarLogoBanco(this.data.bancoId!, { logoUrl: url }).subscribe({
          next: (banco) => {
            this.logoUrlRelativa.set(banco.logoUrl);
            this.subiendoLogo.set(false);
            this.seCreoAlgo.set(true);
          },
          error: () => {
            this.errorLogo.set('Se subió la imagen, pero no se pudo asignar al banco.');
            this.subiendoLogo.set(false);
          }
        });
      },
      error: (err) => {
        this.errorLogo.set(err?.error?.mensaje ?? 'No se pudo subir el logo.');
        this.subiendoLogo.set(false);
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
    const payload = { nombre: valores.nombre };

    this.catalogosService.actualizarBanco(this.data.bancoId!, payload).subscribe({
      next: () => {
        this.guardando.set(false);
        this.dialogRef.close(true);
      },
      error: (err) => {
        this.guardando.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo guardar el banco.');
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
      try {
        await firstValueFrom(this.catalogosService.crearBanco({ nombre: valores.nombre }));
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
