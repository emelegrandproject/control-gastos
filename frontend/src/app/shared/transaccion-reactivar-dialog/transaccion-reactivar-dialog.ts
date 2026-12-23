// ============================================================
// REEMPLAZA: src/app/shared/transaccion-reactivar-dialog/transaccion-reactivar-dialog.ts
// ============================================================
//
// Modal combinado (acordado 21 nov 2026): muestra el historial de
// TransaccionDescuentos de la transacción (montos, si ya se aplicó en
// nómina, reactivaciones previas con su comentario y quién la reactivó).
//
// Cambio de esta entrega (7 dic 2026, Caso 4 punto 5): el formulario de
// "Reactivar" directo se reemplaza por Aceptar/Rechazar — solo se muestra
// cuando la transacción está en Estado = Reactivar (ya hay una solicitud
// del Ejecutivo pendiente de respuesta). Se muestra primero el motivo que
// escribió el Ejecutivo al solicitar, y debajo un único campo de
// comentario que se reutiliza para cualquiera de los 2 botones (Aceptar/
// Rechazar) — cada uno llama a responderReactivacion con aceptar=true/false.
// Solo Administrador/Finanzas llegan a abrir esto.

import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { TransaccionesService } from '../../core/services/transacciones';
import { Transaccion, TransaccionDescuento } from '../../core/models/transaccion.models';

export interface TransaccionReactivarDialogData {
  transaccion: Transaccion;
}

@Component({
  selector: 'app-transaccion-reactivar-dialog',
  imports: [
    CurrencyPipe,
    DatePipe,
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './transaccion-reactivar-dialog.html',
  styleUrl: './transaccion-reactivar-dialog.scss'
})
export class TransaccionReactivarDialog implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly transaccionesService = inject(TransaccionesService);
  private readonly dialogRef = inject(MatDialogRef<TransaccionReactivarDialog, boolean>);
  protected readonly data = inject<TransaccionReactivarDialogData>(MAT_DIALOG_DATA);

  protected readonly cargandoHistorial = signal(true);
  protected readonly historial = signal<TransaccionDescuento[]>([]);

  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);

  // Reutilizado para Aceptar y para Rechazar: el comentario es obligatorio
  // en ambos casos (motivo de aceptación o motivo de rechazo).
  protected readonly formulario = this.fb.nonNullable.group({
    comentario: ['', [Validators.required, Validators.maxLength(500)]]
  });

  // true mientras se guarda la respuesta de Rechazar, para distinguir el
  // spinner del botón correcto (Aceptar vs Rechazar) sin dos señales.
  protected readonly guardandoRechazo = signal(false);

  // El formulario de responder (Aceptar/Rechazar) solo se muestra cuando la
  // transacción sigue en Estado = Reactivar (ya hay una solicitud del
  // Ejecutivo pendiente de respuesta). Antes la condición dependía del
  // historial (!historial()[0].reactivado); ahora depende directamente del
  // estado, que es la fuente de verdad.
  protected get puedeResponder(): boolean {
    return this.data.transaccion.estado === 'Reactivar';
  }

  ngOnInit(): void {
    this.transaccionesService.obtenerDescuentos(this.data.transaccion.id).subscribe({
      next: (historial) => {
        this.historial.set(historial);
        this.cargandoHistorial.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar el historial de descuentos de esta transacción.');
        this.cargandoHistorial.set(false);
      }
    });
  }

  protected aceptar(): void {
    this.responder(true);
  }

  protected rechazar(): void {
    this.responder(false);
  }

  private responder(aceptar: boolean): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    this.errorMensaje.set(null);
    this.guardando.set(true);
    this.guardandoRechazo.set(!aceptar);

    const valores = this.formulario.getRawValue();

    this.transaccionesService.responderReactivacion(this.data.transaccion.id, {
      aceptar,
      comentario: valores.comentario
    }).subscribe({
      next: () => {
        this.guardando.set(false);
        this.guardandoRechazo.set(false);
        this.dialogRef.close(true);
      },
      error: (err) => {
        this.guardando.set(false);
        this.guardandoRechazo.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo responder la solicitud de reactivación.');
      }
    });
  }

  protected cerrar(): void {
    this.dialogRef.close(false);
  }
}
