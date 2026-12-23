// ============================================================
// ARCHIVO NUEVO — crear en:
// src/app/shared/transaccion-crear-dialog/transaccion-crear-dialog.ts
// ============================================================
//
// Cambio de esta entrega (4 dic 2026): al abrir el diálogo se consulta el
// saldo disponible del mes en curso (GET /transacciones/mi-resumen, mismo
// endpoint que alimenta los indicadores de "Mi transacción"). Reglas:
// - Si el saldo disponible es $0 o negativo, se bloquea todo el
//   formulario con un mensaje de "ya no tienes saldo disponible".
// - Si el monto solicitado excede el saldo disponible, se bloquea el
//   guardado con un mensaje de "saldo insuficiente" hasta que el usuario
//   ajuste el monto.

import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { TransaccionesService } from '../../core/services/transacciones';
import { TipoTransaccion } from '../../core/models/transaccion.models';

@Component({
  selector: 'app-transaccion-crear-dialog',
  imports: [
    CurrencyPipe,
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './transaccion-crear-dialog.html',
  styleUrl: './transaccion-crear-dialog.scss'
})
export class TransaccionCrearDialog implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly transaccionesService = inject(TransaccionesService);
  private readonly dialogRef = inject(MatDialogRef<TransaccionCrearDialog, boolean>);

  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);

  // Saldo disponible del mes en curso. null mientras carga; una vez
  // cargado, nunca vuelve a null (si falla la consulta se asume 0 para no
  // dejar solicitar con un dato que no se pudo verificar).
  protected readonly cargandoSaldo = signal(true);
  protected readonly saldoDisponible = signal<number | null>(null);

  protected readonly sinSaldo = computed(() => {
    const saldo = this.saldoDisponible();
    return saldo !== null && saldo <= 0;
  });

  protected readonly formulario = this.fb.nonNullable.group({
    tipoTransaccion: new FormControl<TipoTransaccion | null>(null, [Validators.required]),
    montoSolicitado: ['', [Validators.required, Validators.pattern(/^\d{1,9}(\.\d{1,2})?$/)]],
    justificacion: ['']
  });

  ngOnInit(): void {
    this.transaccionesService.obtenerMiResumen().subscribe({
      next: (resumen) => {
        this.saldoDisponible.set(resumen.saldo);
        this.cargandoSaldo.set(false);
      },
      error: () => {
        // No se pudo verificar el saldo: se trata como sin saldo
        // disponible, para no dejar pasar una solicitud sin validar.
        this.saldoDisponible.set(0);
        this.cargandoSaldo.set(false);
      }
    });
  }

  protected formatearMonto(evento: Event): void {
    const input = evento.target as HTMLInputElement;
    const limpio = input.value.replace(/[^\d.]/g, '');
    this.formulario.controls.montoSolicitado.setValue(limpio, { emitEvent: false });
    // El monto cambió: cualquier aviso de saldo insuficiente anterior ya
    // no aplica necesariamente, se vuelve a evaluar hasta el próximo guardar().
    if (this.errorMensaje() === this.mensajeSaldoInsuficiente()) {
      this.errorMensaje.set(null);
    }
  }

  private mensajeSaldoInsuficiente(): string {
    return 'Ya no tienes saldo suficiente para ese monto. Ajusta el monto al saldo disponible.';
  }

  // Corrección (9 dic 2026): mismo patrón que transaccion-remanente-dialog
  // — al salir del campo ("Monto solicitado"), se muestra el valor
  // formateado con separador de miles y 2 decimales (ej. "1,000.00") SOLO
  // en lo que se ve en el <input> (vía el DOM), nunca en el FormControl:
  // montoSolicitado sigue guardando el número plano ("1000"), que es lo
  // que valida Validators.pattern y lo que se envía al backend (Number(...)
  // en guardar()). Al volver a enfocar el campo, se restaura el número
  // plano para que sea editable sin que las comas estorben.
  protected onBlurMonto(evento: FocusEvent): void {
    const input = evento.target as HTMLInputElement;
    const valor = this.formulario.controls.montoSolicitado.value;
    const numero = Number(valor);
    if (!valor || Number.isNaN(numero)) {
      return;
    }
    // Corrección (9 dic 2026): faltaba el signo "$" al inicio.
    input.value = '$' + numero.toLocaleString('es-MX', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }

  protected onFocusMonto(evento: FocusEvent): void {
    const input = evento.target as HTMLInputElement;
    input.value = this.formulario.controls.montoSolicitado.value;
  }

  protected guardar(): void {
    if (this.sinSaldo()) {
      return;
    }

    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    const montoSolicitado = Number(this.formulario.getRawValue().montoSolicitado);
    const saldo = this.saldoDisponible() ?? 0;

    if (montoSolicitado > saldo) {
      this.errorMensaje.set(this.mensajeSaldoInsuficiente());
      return;
    }

    this.errorMensaje.set(null);
    this.guardando.set(true);

    const valores = this.formulario.getRawValue();

    this.transaccionesService.crear({
      tipoTransaccion: valores.tipoTransaccion!,
      montoSolicitado,
      justificacion: valores.justificacion || null
    }).subscribe({
      next: () => {
        this.guardando.set(false);
        this.dialogRef.close(true);
      },
      error: (err) => {
        this.guardando.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo crear la transacción.');
      }
    });
  }

  protected cancelar(): void {
    this.dialogRef.close(false);
  }
}
