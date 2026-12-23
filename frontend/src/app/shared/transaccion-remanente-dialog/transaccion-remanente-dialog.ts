// ============================================================
// ARCHIVO NUEVO — crear en:
// src/app/shared/transaccion-remanente-dialog/transaccion-remanente-dialog.ts
// ============================================================
//
// Comprobación del remanente (dinero que sobró y hay que regresar a la
// empresa). Reglas de negocio ya implementadas en el backend:
// - TipoComprobante = 'Remanente' → NO se homologa contra el catálogo SAT,
//   no requiere Uuid ni ClaveProductoServicio.
// - TipoGastoId fijo = 30 en el backend; no se pide al usuario.
// - Evidencia: imagen (comprobante de depósito/transferencia), no CFDI.
//
// Cambio de esta entrega (4 dic 2026):
// - El usuario ahora CAPTURA el monto que realmente depositó (antes se
//   forzaba siempre a montoDiferencia). Se compara contra el remanente
//   pendiente:
//     · Si lo digitado es MENOR, se avisa "El remanente es menor" y, al
//       confirmar, se guarda esa comprobación parcial: el backend resta
//       el monto del pendiente y la transacción queda abierta para subir
//       otra evidencia por la diferencia (puede repetirse varias veces).
//     · Si lo digitado es MAYOR, se avisa "El Remanente es mayor" y, al
//       confirmar, se acepta tal cual: el backend cierra el remanente en
//       $0 sin generar ningún saldo a favor.
//     · Si es exactamente igual, se guarda directo, sin aviso.
// - Fix: el endpoint de subida ahora sí acepta imágenes (antes solo
//   aceptaba PDF/XML, por eso fallaba "No se pudo subir la imagen de
//   evidencia" — ver ArchivosController.cs).
// - Comentario limitado a 121 caracteres, con contador y tooltip de aviso
//   al llegar al límite.
//
// Cambio de esta entrega (4 dic 2026): la evidencia del depósito ahora se
// manda en rutaArchivoFichas (campo propio), no en rutaArchivoPdf (que es
// para el PDF del CFDI de una comprobación normal).

import { Component, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { TransaccionesService } from '../../core/services/transacciones';
import { Transaccion, AgregarComprobantePayload } from '../../core/models/transaccion.models';

export interface TransaccionRemanenteDialogData {
  transaccion: Transaccion;
}

const LIMITE_COMENTARIO = 121;

@Component({
  selector: 'app-transaccion-remanente-dialog',
  imports: [
    CurrencyPipe,
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatTooltipModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './transaccion-remanente-dialog.html',
  styleUrl: './transaccion-remanente-dialog.scss'
})
export class TransaccionRemanenteDialog {
  private readonly fb = inject(FormBuilder);
  private readonly transaccionesService = inject(TransaccionesService);
  private readonly dialogRef = inject(MatDialogRef<TransaccionRemanenteDialog, boolean>);
  protected readonly data = inject<TransaccionRemanenteDialogData>(MAT_DIALOG_DATA);

  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);

  protected archivoEvidencia: File | null = null;
  protected readonly nombreArchivoEvidencia = signal<string | null>(null);
  protected readonly previsualizacion = signal<string | null>(null);

  // Remanente pendiente de devolver (lo que debe el usuario a la empresa),
  // mostrado como referencia fija arriba del formulario.
  protected readonly montoRemanente = this.data.transaccion.montoDiferencia ?? 0;

  protected readonly limiteComentario = LIMITE_COMENTARIO;
  protected readonly mostrarAvisoLimite = signal(false);

  protected readonly formulario = this.fb.nonNullable.group({
    montoDepositado: ['', [Validators.required, Validators.pattern(/^\d{1,9}(\.\d{1,2})?$/)]],
    comentario: ['', [Validators.maxLength(LIMITE_COMENTARIO)]]
  });

  protected readonly comentarioLongitud = signal(0);

  // Aviso de confirmación ('menor' | 'mayor' | null). Se calcula al dar
  // "Guardar remanente"; si el usuario confirma, subirYGuardar() procede
  // con la subida sin volver a comparar.
  protected readonly tipoAviso = signal<'menor' | 'mayor' | null>(null);

  protected seleccionarArchivo(evento: Event): void {
    const input = evento.target as HTMLInputElement;
    const archivo = input.files?.[0] ?? null;
    if (!archivo) {
      return;
    }

    this.archivoEvidencia = archivo;
    this.nombreArchivoEvidencia.set(archivo.name);

    const lector = new FileReader();
    lector.onload = () => this.previsualizacion.set(lector.result as string);
    lector.readAsDataURL(archivo);
  }

  // Formatea el monto digitado igual que el resto de la app (solo dígitos
  // y punto decimal) y actualiza el contador de caracteres del comentario
  // cuando el evento viene del textarea.
  protected formatearMonto(evento: Event): void {
    const input = evento.target as HTMLInputElement;
    const limpio = input.value.replace(/[^\d.]/g, '');
    this.formulario.controls.montoDepositado.setValue(limpio, { emitEvent: false });
  }

  // Corrección (9 dic 2026): al salir del campo ("Monto depositado"), se
  // muestra el valor formateado con separador de miles y 2 decimales (ej.
  // "2,000.00") — SOLO en lo que se ve en el <input> (vía el DOM), nunca en
  // el FormControl: montoDepositado sigue guardando el número plano
  // ("2000"), que es lo que valida Validators.pattern y lo que se envía al
  // backend (Number(...) en guardar()). Al volver a enfocar el campo
  // (onFocusMonto), se restaura el número plano para que sea editable sin
  // que las comas estorben.
  protected onBlurMonto(evento: FocusEvent): void {
    const input = evento.target as HTMLInputElement;
    const valor = this.formulario.controls.montoDepositado.value;
    const numero = Number(valor);
    if (!valor || Number.isNaN(numero)) {
      return;
    }
    // Corrección (9 dic 2026): faltaba el signo "$" al inicio.
    input.value = '$' + numero.toLocaleString('es-MX', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }

  protected onFocusMonto(evento: FocusEvent): void {
    const input = evento.target as HTMLInputElement;
    input.value = this.formulario.controls.montoDepositado.value;
  }

  protected actualizarContadorComentario(evento: Event): void {
    const textarea = evento.target as HTMLTextAreaElement;
    this.comentarioLongitud.set(textarea.value.length);
    this.mostrarAvisoLimite.set(textarea.value.length >= this.limiteComentario);
  }

  // Al confirmar el aviso ("Sí, continuar"), ya no se vuelve a comparar:
  // se procede directo con el monto que quedó capturado.
  protected confirmarAviso(): void {
    this.tipoAviso.set(null);
    this.subirYGuardar();
  }

  protected cancelarAviso(): void {
    this.tipoAviso.set(null);
  }

  protected guardar(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    if (!this.archivoEvidencia) {
      this.errorMensaje.set('Adjunta la imagen del comprobante de depósito del remanente.');
      return;
    }

    this.errorMensaje.set(null);

    const montoDepositado = Number(this.formulario.getRawValue().montoDepositado);

    if (montoDepositado < this.montoRemanente) {
      this.tipoAviso.set('menor');
      return;
    }
    if (montoDepositado > this.montoRemanente) {
      this.tipoAviso.set('mayor');
      return;
    }

    // Exactamente igual: se guarda directo, sin aviso.
    this.subirYGuardar();
  }

  private subirYGuardar(): void {
    if (!this.archivoEvidencia) {
      return;
    }

    const montoDepositado = Number(this.formulario.getRawValue().montoDepositado);

    this.guardando.set(true);

    this.transaccionesService.subirComprobante(this.archivoEvidencia).subscribe({
      next: (respuestaArchivo) => {
        const payload: AgregarComprobantePayload = {
          tipoComprobante: 'Remanente',
          rutaArchivoXml: null,
          rutaArchivoPdf: null,
          rutaArchivoFichas: respuestaArchivo.url,
          uuid: null,
          rfcEmisor: null,
          nombreEmisor: null,
          rfcReceptor: null,
          nombreReceptor: null,
          claveProductoServicio: null,
          subtotal: montoDepositado,
          total: montoDepositado,
          totalImpuestosTrasladados: null,
          importeIva: null,
          tasaIva: null,
          tipoGastoIdElegido: null
        };

        this.transaccionesService.agregarComprobante(this.data.transaccion.id, payload).subscribe({
          next: () => {
            this.guardando.set(false);
            this.dialogRef.close(true);
          },
          error: (err) => {
            this.guardando.set(false);
            this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo registrar el remanente.');
          }
        });
      },
      error: () => {
        this.guardando.set(false);
        this.errorMensaje.set('No se pudo subir la imagen de evidencia. Intenta de nuevo.');
      }
    });
  }

  protected cancelar(): void {
    this.dialogRef.close(false);
  }
}
