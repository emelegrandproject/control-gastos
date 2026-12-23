// ============================================================
// ARCHIVO ACTUALIZADO — reemplazar en:
// src/app/shared/transaccion-aprobar-rechazar-dialog/transaccion-aprobar-rechazar-dialog.ts
// ============================================================
//
// Modal combinado para el Aprobador (Coordinador/Ejecutivo): muestra el
// detalle de la solicitud (usuario, monto, justificación, si excede
// presupuesto o requiere aprobación del Ejecutivo) y permite Aprobar
// (con monto editable, por si se aprueba un monto distinto al
// solicitado) o Rechazar (con motivo obligatorio y el checkbox de
// permitir editar y reenviar). El backend decide toda la lógica de
// negocio (a quién le toca aprobar, si falta el Ejecutivo, etc.) — este
// modal solo manda la acción y muestra el resultado o el error tal cual
// lo devuelve TransaccionService.AprobarAsync/RechazarAsync.
//
// Cambio de esta entrega (5 dic 2026, feedback por video del usuario):
// el campo "Monto a aprobar" ahora usa el patrón "type-to-replace" (clic
// no hace nada; al teclear un dígito se borra todo y se escribe el
// número nuevo desde cero), con el signo "$" visible siempre — mismo
// helper que usan transaccion-depositar-dialog y centro-costo-dialog.
// Ver core/utils/monto-input.util.ts para el detalle de cómo funciona.

import { Component, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { TransaccionesService } from '../../core/services/transacciones';
import { Transaccion } from '../../core/models/transaccion.models';
import { inicializarMontoControl, manejarTecleoMonto, montoControlANumero } from '../../core/utils/monto-input.util';

export interface TransaccionAprobarRechazarDialogData {
  transaccion: Transaccion;
  // true = "Ver detalle": el Coordinador ya aprobó esta transacción y solo
  // falta el Ejecutivo. Se muestra el mismo detalle, pero SIN los botones
  // Aprobar/Rechazar (ya no le corresponde actuar) — solo "Cerrar".
  // Corrige que el icono "Revisar solicitud" se quedara clickeable para el
  // Coordinador después de aprobar, hasta que recargaba la página
  // (Task #183, 6 dic 2026).
  soloLectura?: boolean;
}

type ModoDialogo = 'revisar' | 'aprobar' | 'rechazar';

@Component({
  selector: 'app-transaccion-aprobar-rechazar-dialog',
  imports: [
    CurrencyPipe,
    DatePipe,
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatCheckboxModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './transaccion-aprobar-rechazar-dialog.html',
  styleUrl: './transaccion-aprobar-rechazar-dialog.scss'
})
export class TransaccionAprobarRechazarDialog {
  private readonly fb = inject(FormBuilder);
  private readonly transaccionesService = inject(TransaccionesService);
  private readonly dialogRef = inject(MatDialogRef<TransaccionAprobarRechazarDialog, boolean>);
  protected readonly data = inject<TransaccionAprobarRechazarDialogData>(MAT_DIALOG_DATA);

  // 'revisar' = vista inicial con el detalle y los dos botones de acción;
  // 'aprobar'/'rechazar' = el formulario correspondiente ya abierto.
  protected readonly modo = signal<ModoDialogo>('revisar');

  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);

  // Guarda la transacción YA actualizada (tras AprobarAsync) cuando el
  // backend devuelve mensajeInformativo (caso: Coordinador aprobó pero
  // falta el Ejecutivo). El HTML arma el mismo texto de 2 líneas que usa
  // la vista "revisar", con el motivo real (excedePresupuesto vs. toggle
  // de marca) — corrección 5 dic 2026, antes solo se guardaba el nombre
  // del Ejecutivo y el texto siempre decía "por exceder cuota", lo cual
  // era falso cuando el motivo era el toggle de la marca.
  protected readonly transaccionConMensajeInformativo = signal<Transaccion | null>(null);

  protected readonly formularioAprobar = this.fb.nonNullable.group({
    montoAprobado: ['', [Validators.required]]
  });

  protected readonly formularioRechazar = this.fb.nonNullable.group({
    motivoRechazo: ['', [Validators.required, Validators.maxLength(500)]],
    permiteEditarYReenviar: [true]
  });

  constructor() {
    inicializarMontoControl(this.formularioAprobar.controls.montoAprobado, this.data.transaccion.montoSolicitado);
  }

  protected irAAprobar(): void {
    this.errorMensaje.set(null);
    this.modo.set('aprobar');
  }

  protected irARechazar(): void {
    this.errorMensaje.set(null);
    this.modo.set('rechazar');
  }

  protected volverARevisar(): void {
    this.errorMensaje.set(null);
    this.modo.set('revisar');
  }

  // Único manejador del campo de monto: implementa el patrón
  // type-to-replace. Ver core/utils/monto-input.util.ts.
  protected manejarTecleoAprobar(evento: KeyboardEvent): void {
    manejarTecleoMonto(this.formularioAprobar.controls.montoAprobado, evento);
  }

  protected confirmarAprobar(): void {
    if (this.formularioAprobar.invalid) {
      this.formularioAprobar.markAllAsTouched();
      return;
    }

    const montoAprobado = montoControlANumero(this.formularioAprobar.controls.montoAprobado);
    if (montoAprobado <= 0) {
      this.errorMensaje.set('Ingresa un monto válido mayor a 0.');
      return;
    }

    this.errorMensaje.set(null);
    this.guardando.set(true);

    this.transaccionesService.aprobar(this.data.transaccion.id, {
      montoAprobado
    }).subscribe({
      next: (transaccionActualizada) => {
        this.guardando.set(false);
        // AprobarAsync puede devolver éxito con mensajeInformativo (caso: el
        // Coordinador aprobó pero falta el Ejecutivo). El HTML arma el texto
        // (mismo formato de 2 líneas que la vista "revisar") a partir de la
        // transacción completa — ya no del string armado por el backend.
        if (transaccionActualizada.mensajeInformativo) {
          this.transaccionConMensajeInformativo.set(transaccionActualizada);
        } else {
          this.dialogRef.close(true);
        }
      },
      error: (err) => {
        this.guardando.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo aprobar la transacción.');
      }
    });
  }

  protected confirmarRechazar(): void {
    if (this.formularioRechazar.invalid) {
      this.formularioRechazar.markAllAsTouched();
      return;
    }

    this.errorMensaje.set(null);
    this.guardando.set(true);

    const valores = this.formularioRechazar.getRawValue();

    this.transaccionesService.rechazar(this.data.transaccion.id, {
      motivoRechazo: valores.motivoRechazo,
      permiteEditarYReenviar: valores.permiteEditarYReenviar
    }).subscribe({
      next: () => {
        this.guardando.set(false);
        this.dialogRef.close(true);
      },
      error: (err) => {
        this.guardando.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo rechazar la transacción.');
      }
    });
  }

  // Tras ver el mensajeInformativo (aprobación parcial de Coordinador),
  // cierra el modal devolviendo true para refrescar el listado.
  protected cerrarConMensajeInformativo(): void {
    this.dialogRef.close(true);
  }

  protected cerrar(): void {
    this.dialogRef.close(false);
  }
}
