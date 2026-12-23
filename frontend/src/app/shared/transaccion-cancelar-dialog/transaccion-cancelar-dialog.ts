// ============================================================
// ARCHIVO NUEVO — crear en:
// src/app/shared/transaccion-cancelar-dialog/transaccion-cancelar-dialog.ts
// ============================================================
//
// "Eliminar solicitud": soft delete, solo mientras la transacción sigue en
// Solicitada. El motivo es obligatorio (lo exige CancelarTransaccionRequest
// en el backend) y se notifica por correo al Aprobador Coordinador de la
// marca del usuario (TransaccionService.CancelarAsync).

import { Component, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { TransaccionesService } from '../../core/services/transacciones';
import { Transaccion } from '../../core/models/transaccion.models';

export interface TransaccionCancelarDialogData {
  transaccion: Transaccion;
}

@Component({
  selector: 'app-transaccion-cancelar-dialog',
  imports: [
    CurrencyPipe,
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './transaccion-cancelar-dialog.html',
  styleUrl: './transaccion-cancelar-dialog.scss'
})
export class TransaccionCancelarDialog {
  private readonly fb = inject(FormBuilder);
  private readonly transaccionesService = inject(TransaccionesService);
  private readonly dialogRef = inject(MatDialogRef<TransaccionCancelarDialog, boolean>);
  protected readonly data = inject<TransaccionCancelarDialogData>(MAT_DIALOG_DATA);

  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);

  protected readonly formulario = this.fb.nonNullable.group({
    comentarioCancelacion: ['', [Validators.required, Validators.maxLength(500)]]
  });

  protected eliminar(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    this.errorMensaje.set(null);
    this.guardando.set(true);

    const valores = this.formulario.getRawValue();

    this.transaccionesService.cancelar(this.data.transaccion.id, {
      comentarioCancelacion: valores.comentarioCancelacion
    }).subscribe({
      next: () => {
        this.guardando.set(false);
        this.dialogRef.close(true);
      },
      error: (err) => {
        this.guardando.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo eliminar la solicitud.');
      }
    });
  }

  protected cancelar(): void {
    this.dialogRef.close(false);
  }
}
