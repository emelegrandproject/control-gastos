// ============================================================
// ARCHIVO NUEVO — crear en:
// src/app/shared/transaccion-editar-dialog/transaccion-editar-dialog.ts
// ============================================================

import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { TransaccionesService } from '../../core/services/transacciones';
import { Transaccion } from '../../core/models/transaccion.models';

export interface TransaccionEditarDialogData {
  transaccion: Transaccion;
}

@Component({
  selector: 'app-transaccion-editar-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './transaccion-editar-dialog.html',
  styleUrl: './transaccion-editar-dialog.scss'
})
export class TransaccionEditarDialog {
  private readonly fb = inject(FormBuilder);
  private readonly transaccionesService = inject(TransaccionesService);
  private readonly dialogRef = inject(MatDialogRef<TransaccionEditarDialog, boolean>);
  protected readonly data = inject<TransaccionEditarDialogData>(MAT_DIALOG_DATA);

  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);

  protected readonly motivoRechazo = this.data.transaccion.motivoRechazo ?? null;

  protected readonly formulario = this.fb.nonNullable.group({
    montoSolicitado: [
      String(this.data.transaccion.montoSolicitado ?? ''),
      [Validators.required, Validators.pattern(/^\d{1,9}(\.\d{1,2})?$/)]
    ],
    justificacion: [this.data.transaccion.justificacion ?? '']
  });

  protected formatearMonto(evento: Event): void {
    const input = evento.target as HTMLInputElement;
    const limpio = input.value.replace(/[^\d.]/g, '');
    this.formulario.controls.montoSolicitado.setValue(limpio, { emitEvent: false });
  }

  protected guardar(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    this.errorMensaje.set(null);
    this.guardando.set(true);

    const valores = this.formulario.getRawValue();

    this.transaccionesService.editarYReenviar(this.data.transaccion.id, {
      montoSolicitado: Number(valores.montoSolicitado),
      justificacion: valores.justificacion || null
    }).subscribe({
      next: () => {
        this.guardando.set(false);
        this.dialogRef.close(true);
      },
      error: (err) => {
        this.guardando.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo editar y reenviar la transacción.');
      }
    });
  }

  protected cancelar(): void {
    this.dialogRef.close(false);
  }
}
