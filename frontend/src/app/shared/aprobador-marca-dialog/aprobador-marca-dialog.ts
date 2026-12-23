// ============================================================
// REEMPLAZA: src/app/shared/aprobador-marca-dialog/aprobador-marca-dialog.ts
// ============================================================
// Rediseño (14 dic 2026): en vez de 1 combo de Usuario + 1 de Marca (que
// obligaba a abrir el diálogo 2 veces para asignar Coordinador y
// Ejecutivo a la misma Marca), ahora es 1 combo de Marca + 2 combos de
// Usuario, cada uno ya filtrado a su rol exacto (Coordinador/Ejecutivo).
// Cualquiera de los 2 usuarios puede quedar vacío; al menos uno debe
// venir. El backend ignora silenciosamente (sin error) al usuario que
// ya estuviera asignado a esa marca, y guarda el otro.

import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators, ValidatorFn, AbstractControl, ValidationErrors } from '@angular/forms';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { CatalogosService } from '../../core/services/catalogos';
import { MarcaCatalogo, UsuarioAprobadorCatalogo } from '../../core/models/catalogo.models';

export interface AprobadorMarcaDialogData {}

/** Al menos uno de los 2 controles de usuario debe tener valor. */
function alMenosUnUsuarioValidator(): ValidatorFn {
  return (grupo: AbstractControl): ValidationErrors | null => {
    const coordinador = grupo.get('usuarioCoordinadorId')?.value;
    const ejecutivo = grupo.get('usuarioEjecutivoId')?.value;
    return coordinador == null && ejecutivo == null ? { alMenosUno: true } : null;
  };
}

@Component({
  selector: 'app-aprobador-marca-dialog',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatSelectModule, MatButtonModule, MatIconModule, MatProgressSpinnerModule],
  templateUrl: './aprobador-marca-dialog.html',
  styleUrl: './aprobador-marca-dialog.scss'
})
export class AprobadorMarcaDialog implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly catalogosService = inject(CatalogosService);
  private readonly dialogRef = inject(MatDialogRef<AprobadorMarcaDialog>);
  protected readonly data = inject<AprobadorMarcaDialogData>(MAT_DIALOG_DATA);

  protected readonly todosLosUsuarios = signal<UsuarioAprobadorCatalogo[]>([]);
  protected readonly marcas = signal<MarcaCatalogo[]>([]);
  protected readonly cargando = signal(true);
  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);

  protected readonly usuariosCoordinadores = computed(() =>
    this.todosLosUsuarios().filter((u) => u.rol === 'Aprobador Coordinador')
  );

  protected readonly usuariosEjecutivos = computed(() =>
    this.todosLosUsuarios().filter((u) => u.rol === 'Aprobador Ejecutivo')
  );

  protected readonly formulario = this.fb.group(
    {
      marcaId: new FormControl<number | null>(null, [Validators.required]),
      usuarioCoordinadorId: new FormControl<number | null>(null),
      usuarioEjecutivoId: new FormControl<number | null>(null)
    },
    { validators: alMenosUnUsuarioValidator() }
  );

  ngOnInit(): void {
    this.catalogosService.listarUsuariosAprobadores().subscribe({
      next: (usuarios) => {
        this.todosLosUsuarios.set(usuarios);

        this.catalogosService.listarMarcas().subscribe({
          next: (marcas) => {
            this.marcas.set(marcas);
            this.cargando.set(false);
          },
          error: () => {
            this.errorMensaje.set('No se pudieron cargar las marcas.');
            this.cargando.set(false);
          }
        });
      },
      error: () => {
        this.errorMensaje.set('No se pudieron cargar los usuarios con rol de Aprobador.');
        this.cargando.set(false);
      }
    });
  }

  protected cancelar(): void {
    this.dialogRef.close(false);
  }

  protected guardar(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    this.errorMensaje.set(null);
    this.guardando.set(true);

    const valores = this.formulario.getRawValue();
    const payload = {
      marcaId: valores.marcaId!,
      usuarioCoordinadorId: valores.usuarioCoordinadorId,
      usuarioEjecutivoId: valores.usuarioEjecutivoId
    };

    this.catalogosService.crearAprobadorMarca(payload).subscribe({
      next: () => {
        this.guardando.set(false);
        this.dialogRef.close(true);
      },
      error: (err) => {
        this.guardando.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo guardar la asignación.');
      }
    });
  }
}
