import { Component, OnInit, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormControl, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { forkJoin, firstValueFrom } from 'rxjs';
import { CatalogosService } from '../../core/services/catalogos';
import { UsuariosService } from '../../core/services/usuarios';
import { TipoDeGastoCatalogo, ProyectoCatalogo } from '../../core/models/catalogo.models';
import { Usuario } from '../../core/models/usuario.models';

export interface CatalogoGastoTrabajadorDialogData {
  registroId?: number;
}

const MAX_FILAS = 11;

function montoValidator(control: AbstractControl): ValidationErrors | null {
  const valor = (control.value as string ?? '').replace(/[$,]/g, '');
  if (!valor) {
    return { required: true };
  }
  return /^\d{1,7}(\.\d{1,2})?$/.test(valor) ? null : { formato: true };
}

@Component({
  selector: 'app-catalogo-gasto-trabajador-dialog',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, MatProgressSpinnerModule, MatTooltipModule],
  templateUrl: './catalogo-gasto-trabajador-dialog.html',
  styleUrl: './catalogo-gasto-trabajador-dialog.scss'
})
export class CatalogoGastoTrabajadorDialog implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly catalogosService = inject(CatalogosService);
  private readonly usuariosService = inject(UsuariosService);
  private readonly dialogRef = inject(MatDialogRef<CatalogoGastoTrabajadorDialog>);
  protected readonly data = inject<CatalogoGastoTrabajadorDialogData>(MAT_DIALOG_DATA);

  protected readonly esEdicion = this.data.registroId != null;

  protected readonly cargando = signal(true);
  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly seCreoAlgo = signal(false);

  protected readonly usuarios = signal<Usuario[]>([]);
  protected readonly tiposDeGasto = signal<TipoDeGastoCatalogo[]>([]);
  protected readonly proyectos = signal<ProyectoCatalogo[]>([]);

  protected readonly formulario = this.fb.nonNullable.group({
    usuarioId: new FormControl<number | null>(null, [Validators.required]),
    tipoDeGastoId: new FormControl<number | null>(null, [Validators.required]),
    proyectoId: new FormControl<number | null>(null, [Validators.required]),
    monto: ['', [Validators.required, montoValidator]]
  });

  protected readonly filas = this.fb.array([this.crearFilaVacia()]);
  protected readonly formularioMultiple = this.fb.group({ filas: this.filas });

  private crearFilaVacia() {
    return this.fb.nonNullable.group({
      usuarioId: new FormControl<number | null>(null, [Validators.required]),
      tipoDeGastoId: new FormControl<number | null>(null, [Validators.required]),
      proyectoId: new FormControl<number | null>(null, [Validators.required]),
      monto: ['', [Validators.required, montoValidator]]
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

  // ===== Formato de moneda para "Monto" (igual que Presupuesto mensual) =====

  protected formatearMonto(control: FormControl<string>, evento: Event): void {
    const input = evento.target as HTMLInputElement;
    let limpio = input.value.replace(/[^\d.]/g, '');

    const partes = limpio.split('.');
    let entero = (partes[0] ?? '').slice(0, 7);
    let decimal = partes.length > 1 ? partes.slice(1).join('').slice(0, 2) : null;

    let textoFinal = entero ? Number(entero).toLocaleString('en-US') : '';
    if (decimal !== null) {
      textoFinal += '.' + decimal;
    }

    control.setValue(textoFinal ? '$' + textoFinal : '', { emitEvent: false });
  }

  protected forzarDecimalesMonto(control: FormControl<string>): void {
    const valor = control.value;
    if (!valor) {
      return;
    }

    const sinSimbolo = valor.replace(/[$,]/g, '');
    const [entero, decimal] = sinSimbolo.split('.');
    const enteroFormateado = entero ? Number(entero).toLocaleString('en-US') : '';
    const decimalCompleto = (decimal ?? '').padEnd(2, '0').slice(0, 2);

    control.setValue(`$${enteroFormateado}.${decimalCompleto}`, { emitEvent: false });
  }

  ngOnInit(): void {
    forkJoin({
      usuarios: this.usuariosService.listar(),
      tiposDeGasto: this.catalogosService.listarTiposDeGasto(),
      proyectos: this.catalogosService.listarProyectos()
    }).subscribe({
      next: ({ usuarios, tiposDeGasto, proyectos }) => {
        this.usuarios.set(usuarios.filter((u) => u.activo));
        this.tiposDeGasto.set(tiposDeGasto);
        this.proyectos.set(proyectos);

        if (!this.esEdicion) {
          this.cargando.set(false);
          return;
        }

        this.catalogosService.listarCatalogoGastoTrabajador().subscribe({
          next: (registros) => {
            const registro = registros.find((r) => r.id === this.data.registroId);
            if (!registro) {
              this.errorMensaje.set('No se encontró el registro.');
              this.cargando.set(false);
              return;
            }

            this.formulario.patchValue({
              usuarioId: registro.usuarioId,
              tipoDeGastoId: registro.tipoDeGastoId,
              proyectoId: registro.proyectoId,
              monto: '$' + registro.monto.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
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
        this.errorMensaje.set('No se pudo cargar la información necesaria.');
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
      usuarioId: valores.usuarioId!,
      tipoDeGastoId: valores.tipoDeGastoId!,
      proyectoId: valores.proyectoId!,
      monto: Number(valores.monto.replace(/[$,]/g, ''))
    };

    this.catalogosService.actualizarCatalogoGastoTrabajador(this.data.registroId!, payload).subscribe({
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
      const payload = {
        usuarioId: valores.usuarioId!,
        tipoDeGastoId: valores.tipoDeGastoId!,
        proyectoId: valores.proyectoId!,
        monto: Number(String(valores.monto).replace(/[$,]/g, ''))
      };
      try {
        await firstValueFrom(this.catalogosService.crearCatalogoGastoTrabajador(payload));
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
