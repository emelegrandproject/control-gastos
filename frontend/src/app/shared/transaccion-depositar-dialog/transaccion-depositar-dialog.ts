// ============================================================
// ARCHIVO ACTUALIZADO — reemplazar en:
// src/app/shared/transaccion-depositar-dialog/transaccion-depositar-dialog.ts
// ============================================================
//
// Cambio de esta entrega (5 dic 2026, feedback por video del usuario):
// el campo "Monto depositado" ahora usa el patrón "type-to-replace"
// (clic no hace nada; al teclear un dígito se borra todo y se escribe el
// número nuevo desde cero), con el signo "$" visible siempre — mismo
// helper que usan transaccion-aprobar-rechazar-dialog y
// centro-costo-dialog. Ver core/utils/monto-input.util.ts para el
// detalle de cómo funciona.

import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { TransaccionesService } from '../../core/services/transacciones';
import { Transaccion } from '../../core/models/transaccion.models';
import { inicializarMontoControl, manejarTecleoMonto, montoControlANumero } from '../../core/utils/monto-input.util';

export interface TransaccionDepositarDialogData {
  transaccion: Transaccion;
}

@Component({
  selector: 'app-transaccion-depositar-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './transaccion-depositar-dialog.html',
  styleUrl: './transaccion-depositar-dialog.scss'
})
export class TransaccionDepositarDialog {
  private readonly fb = inject(FormBuilder);
  private readonly transaccionesService = inject(TransaccionesService);
  private readonly dialogRef = inject(MatDialogRef<TransaccionDepositarDialog, boolean>);
  protected readonly data = inject<TransaccionDepositarDialogData>(MAT_DIALOG_DATA);

  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);

  protected readonly formulario = this.fb.nonNullable.group({
    montoDepositado: ['', [Validators.required]]
  });

  constructor() {
    const montoInicial = this.data.transaccion.montoAprobado ?? this.data.transaccion.montoSolicitado ?? 0;
    inicializarMontoControl(this.formulario.controls.montoDepositado, montoInicial);
  }

  // Único manejador del campo: implementa el patrón type-to-replace
  // (clic no hace nada; el primer dígito tecleado borra todo y empieza
  // un número nuevo). Ver core/utils/monto-input.util.ts.
  protected manejarTecleo(evento: KeyboardEvent): void {
    manejarTecleoMonto(this.formulario.controls.montoDepositado, evento);
  }

  protected guardar(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    const montoDepositado = montoControlANumero(this.formulario.controls.montoDepositado);
    if (montoDepositado <= 0) {
      this.errorMensaje.set('Ingresa un monto válido mayor a 0.');
      return;
    }

    this.errorMensaje.set(null);
    this.guardando.set(true);

    this.transaccionesService.depositar(this.data.transaccion.id, {
      montoDepositado
    }).subscribe({
      next: () => {
        this.guardando.set(false);
        this.dialogRef.close(true);
      },
      error: (err) => {
        this.guardando.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo registrar el depósito.');
      }
    });
  }

  protected cancelar(): void {
    this.dialogRef.close(false);
  }
}
