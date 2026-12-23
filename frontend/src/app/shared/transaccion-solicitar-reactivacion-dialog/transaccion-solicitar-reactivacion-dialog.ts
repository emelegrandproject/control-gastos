// ============================================================
// ARCHIVO NUEVO — crear en:
// src/app/shared/transaccion-solicitar-reactivacion-dialog/transaccion-solicitar-reactivacion-dialog.ts
// ============================================================
//
// Caso 4, punto 5 (7 dic 2026): modal simple que usa el Aprobador
// Ejecutivo de la marca para solicitar que Administrador/Finanzas
// reactiven una transacción en Estado = Descuento. El único "criterio
// objetivo" que se le exige es escribir un motivo obligatorio — queda
// documentado y auditable en el historial de la transacción (acordado
// explícitamente con el usuario: sin reglas de monto/plazo/intentos).

import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { TransaccionesService } from '../../core/services/transacciones';
import { Transaccion } from '../../core/models/transaccion.models';

export interface TransaccionSolicitarReactivacionDialogData {
  transaccion: Transaccion;
}

@Component({
  selector: 'app-transaccion-solicitar-reactivacion-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './transaccion-solicitar-reactivacion-dialog.html',
  styleUrl: './transaccion-solicitar-reactivacion-dialog.scss'
})
export class TransaccionSolicitarReactivacionDialog {
  private readonly fb = inject(FormBuilder);
  private readonly transaccionesService = inject(TransaccionesService);
  private readonly dialogRef = inject(MatDialogRef<TransaccionSolicitarReactivacionDialog, boolean>);
  protected readonly data = inject<TransaccionSolicitarReactivacionDialogData>(MAT_DIALOG_DATA);

  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);

  protected readonly formulario = this.fb.nonNullable.group({
    comentarioSolicitud: ['', [Validators.required, Validators.maxLength(500)]]
  });

  protected solicitar(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    this.errorMensaje.set(null);
    this.guardando.set(true);

    const valores = this.formulario.getRawValue();

    this.transaccionesService.solicitarReactivacion(this.data.transaccion.id, {
      comentarioSolicitud: valores.comentarioSolicitud
    }).subscribe({
      next: () => {
        this.guardando.set(false);
        this.dialogRef.close(true);
      },
      error: (err) => {
        this.guardando.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo solicitar la reactivación.');
      }
    });
  }

  protected cerrar(): void {
    this.dialogRef.close(false);
  }
}
