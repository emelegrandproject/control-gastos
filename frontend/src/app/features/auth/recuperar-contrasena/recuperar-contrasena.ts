import { Component, ElementRef, ViewChild, inject, signal, computed } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { RecuperacionService } from '../../../core/services/recuperacion';

@Component({
  selector: 'app-recuperar-contrasena',
  imports: [
    RouterLink,
    ReactiveFormsModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './recuperar-contrasena.html',
  styleUrl: './recuperar-contrasena.scss'
})
export class RecuperarContrasena {
  private readonly fb = inject(FormBuilder);
  private readonly recuperacionService = inject(RecuperacionService);
  private readonly router = inject(Router);

  protected readonly paso = signal<1 | 2>(1);
  protected readonly enviando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly mensajeExito = signal<string | null>(null);

  protected readonly mostrarNuevaContrasena = signal(false);
  protected readonly mostrarConfirmarContrasena = signal(false);

  protected readonly formularioCorreo = this.fb.nonNullable.group({
    correoCorporativo: ['', [Validators.required, Validators.email]]
  });

  protected readonly formularioCodigo = this.fb.nonNullable.group({
    codigo: ['', [Validators.required]],
    nuevaContrasena: ['', [Validators.required, Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[-_$#.*]).{7,21}$/)]],
    confirmarContrasena: ['', [Validators.required]]
  });

  // ===== Reglas de contraseña en vivo =====

  protected readonly nuevaContrasenaValor = toSignal(this.formularioCodigo.controls.nuevaContrasena.valueChanges, { initialValue: '' });
  protected readonly confirmarContrasenaValor = toSignal(this.formularioCodigo.controls.confirmarContrasena.valueChanges, { initialValue: '' });

  protected readonly criterios = computed(() => {
    const valor = this.nuevaContrasenaValor();
    return {
      mayuscula: /[A-Z]/.test(valor),
      minuscula: /[a-z]/.test(valor),
      numero: /\d/.test(valor),
      especial: /[-_$#.*]/.test(valor),
      longitud: valor.length >= 7 && valor.length <= 21
    };
  });

  protected readonly puntosSeguridad = computed(() => {
    const c = this.criterios();
    return [c.mayuscula, c.minuscula, c.numero, c.especial, c.longitud].filter(Boolean).length;
  });

  protected readonly porcentajeSeguridad = computed(() => (this.puntosSeguridad() / 5) * 100);

  protected readonly nivelSeguridad = computed<'bajo' | 'medio' | 'alto'>(() => {
    const puntos = this.puntosSeguridad();
    if (puntos >= 5) return 'alto';
    if (puntos >= 3) return 'medio';
    return 'bajo';
  });

  protected readonly colorNivel = computed(() => {
    const nivel = this.nivelSeguridad();
    return nivel === 'alto' ? '#00B000' : nivel === 'medio' ? '#FFC000' : '#FB0351';
  });

  protected readonly etiquetaNivel = computed(() => {
    const nivel = this.nivelSeguridad();
    return nivel === 'alto' ? 'ALTO' : nivel === 'medio' ? 'MEDIO' : 'BAJO';
  });

  protected readonly mostrarAvisoCoincidencia = computed(() => {
      const confirmar = this.confirmarContrasenaValor();
    const nueva = this.nuevaContrasenaValor();
    return confirmar.length > 0 && nueva !== confirmar;
  });

  protected readonly coincideContrasena = computed(() => {
    const confirmar = this.confirmarContrasenaValor();
    return confirmar.length > 0 && confirmar === this.nuevaContrasenaValor();
  });

  protected readonly caracterNoPermitidoNueva = computed(() => /[^A-Za-z0-9\-_$#.*]/.test(this.nuevaContrasenaValor()));
  protected readonly caracterNoPermitidoConfirmar = computed(() => /[^A-Za-z0-9\-_$#.*]/.test(this.confirmarContrasenaValor()));

  // ===== Acciones =====

  protected solicitarCodigo(): void {
    if (this.formularioCorreo.invalid) {
      this.formularioCorreo.markAllAsTouched();
      return;
    }

    this.errorMensaje.set(null);
    this.enviando.set(true);

    const correo = this.formularioCorreo.getRawValue().correoCorporativo;

    this.recuperacionService.olvideContrasena(correo).subscribe({
      next: (resp) => {
        this.enviando.set(false);
        this.mensajeExito.set(resp.mensaje);
        this.paso.set(2);
      },
      error: (err) => {
        this.enviando.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo enviar el código. Intenta de nuevo.');
      }
    });
  }

  protected restablecerContrasena(): void {
    if (this.formularioCodigo.invalid || this.puntosSeguridad() < 5 || !this.coincideContrasena()) {
      this.formularioCodigo.markAllAsTouched();
      return;
    }

    this.errorMensaje.set(null);
    this.enviando.set(true);

    const correo = this.formularioCorreo.getRawValue().correoCorporativo;
    const datos = this.formularioCodigo.getRawValue();

    this.recuperacionService
      .activarCuenta({
        correoCorporativo: correo,
        codigo: datos.codigo,
        nuevaContrasena: datos.nuevaContrasena,
        confirmarContrasena: datos.confirmarContrasena
      })
      .subscribe({
        next: () => {
          this.enviando.set(false);
          this.router.navigateByUrl('/login');
        },
        error: (err) => {
          this.enviando.set(false);
          this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo actualizar la contraseña. Verifica el código.');
        }
      });
  }

  protected volverAlPaso1(): void {
    this.paso.set(1);
    this.mensajeExito.set(null);
    this.errorMensaje.set(null);
  }
}