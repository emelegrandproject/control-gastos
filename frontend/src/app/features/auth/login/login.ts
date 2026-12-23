import { Component, OnInit, AfterViewInit, OnDestroy, inject, signal, computed, ViewChild, ElementRef } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { debounceTime, distinctUntilChanged, switchMap, of, catchError } from 'rxjs';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { AuthService } from '../../../core/services/auth';

type EstadoCorreo = 'vacio' | 'valido' | 'invalido';

@Component({
  selector: 'app-login',
  imports: [RouterLink, ReactiveFormsModule, MatIconModule, MatTooltipModule],
  templateUrl: './login.html',
  styleUrl: './login.scss'
})
export class Login implements OnInit, AfterViewInit, OnDestroy {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  @ViewChild('globeCanvas') globeCanvas!: ElementRef<HTMLCanvasElement>;

  protected readonly cargando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly recordarUsuario = signal(false);
  protected readonly passwordTocada = signal(false);

  // ===== Toggle de tema =====
  protected readonly esModoOscuro = signal<boolean>(false);

  protected readonly formulario = this.fb.nonNullable.group({
    correoCorporativo: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  // ===== Validación en vivo del correo contra la base de datos =====
  protected readonly estadoCorreo = toSignal(
    this.formulario.controls.correoCorporativo.valueChanges.pipe(
      debounceTime(450),
      distinctUntilChanged(),
      switchMap((correo) => {
        if (!correo || this.formulario.controls.correoCorporativo.hasError('email')) {
          return of<EstadoCorreo>('vacio');
        }
        return this.authService.existeCorreo(correo).pipe(
          switchMap((resp) => of<EstadoCorreo>(resp.existe ? 'valido' : 'invalido')),
          catchError(() => of<EstadoCorreo>('vacio'))
        );
      })
    ),
    { initialValue: 'vacio' as EstadoCorreo }
  );

  // ===== Password en verde al perder el foco si tiene contenido =====
  protected readonly passwordConContenido = computed(() => {
    const valor = this.formulario.controls.password.value;
    return this.passwordTocada() && !!valor && valor.length > 0;
  });

  // ===== Control del loop del globo =====
  private animacionId: number | null = null;
  private resizeHandler: (() => void) | null = null;

  ngOnInit(): void {
    const temaGuardado = localStorage.getItem('tema-oscuro');
    this.esModoOscuro.set(temaGuardado === 'true');

    const correoRecordado = this.authService.obtenerCorreoRecordado();
    if (correoRecordado) {
      this.formulario.controls.correoCorporativo.setValue(correoRecordado);
      this.recordarUsuario.set(true);
    }
  }

  ngAfterViewInit(): void {
    this.iniciarGlobo();
  }

  ngOnDestroy(): void {
    if (this.animacionId !== null) {
      cancelAnimationFrame(this.animacionId);
    }
    if (this.resizeHandler) {
      window.removeEventListener('resize', this.resizeHandler);
    }
  }

  // ===== Wireframe Globe Animation =====
  private iniciarGlobo(): void {
    const canvas = this.globeCanvas?.nativeElement;
    if (!canvas) return;

    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    // Ajustar tamaño del canvas (HiDPI)
    const resize = () => {
      const dpr = window.devicePixelRatio || 1;
      canvas.width = canvas.offsetWidth * dpr;
      canvas.height = canvas.offsetHeight * dpr;
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    };
    resize();
    this.resizeHandler = resize;
    window.addEventListener('resize', resize);

    // Distribución Fibonacci para puntos uniformes en esfera
    const numPuntos = 160;
    const phi = Math.PI * (3 - Math.sqrt(5));
    const puntos: { x: number; y: number; z: number }[] = [];

    // Radio dinámico según tamaño del canvas
    const getRadio = () => Math.min(canvas.offsetWidth, canvas.offsetHeight) * 0.32;

    for (let i = 0; i < numPuntos; i++) {
      const y = 1 - (i / (numPuntos - 1)) * 2;
      const radioEnY = Math.sqrt(1 - y * y);
      const theta = phi * i;
      puntos.push({
        x: Math.cos(theta) * radioEnY,
        y: y,
        z: Math.sin(theta) * radioEnY
      });
    }

    let anguloY = 0;
    let anguloX = 0.25;

    const dibujar = () => {
      const ancho = canvas.offsetWidth;
      const alto = canvas.offsetHeight;
      const radio = getRadio();
      const cx = ancho / 2;
      const cy = alto / 2;

      ctx.clearRect(0, 0, ancho, alto);

      // Rotar puntos
      const cosY = Math.cos(anguloY);
      const sinY = Math.sin(anguloY);
      const cosX = Math.cos(anguloX);
      const sinX = Math.sin(anguloX);

      const rotados = puntos.map(p => {
        const x1 = p.x * radio * cosY - p.z * radio * sinY;
        const z1 = p.x * radio * sinY + p.z * radio * cosY;
        const y1 = p.y * radio * cosX - z1 * sinX;
        const z2 = p.y * radio * sinX + z1 * cosX;
        return { x: x1, y: y1, z: z2 };
      });

      // Color primario Now UI
      const colorPrimario = '249, 99, 50'; // #f96332 en RGB

      // Dibujar líneas entre puntos cercanos
      const distanciaMax = radio * 0.42;
      ctx.lineWidth = 0.7;

      for (let i = 0; i < rotados.length; i++) {
        for (let j = i + 1; j < rotados.length; j++) {
          const p1 = rotados[i];
          const p2 = rotados[j];
          const dist = Math.sqrt(
            (p1.x - p2.x) ** 2 + (p1.y - p2.y) ** 2 + (p1.z - p2.z) ** 2
          );

          if (dist < distanciaMax) {
            const opacidad = ((p1.z + radio) / (2 * radio) + (p2.z + radio) / (2 * radio)) / 2;
            ctx.strokeStyle = `rgba(${colorPrimario}, ${0.08 + opacidad * 0.18})`;
            ctx.beginPath();
            ctx.moveTo(cx + p1.x, cy + p1.y);
            ctx.lineTo(cx + p2.x, cy + p2.y);
            ctx.stroke();
          }
        }
      }

      // Dibujar puntos
      rotados.forEach(p => {
        const opacidad = (p.z + radio) / (2 * radio);
        const tamano = 1.2 + opacidad * 1.4;
        ctx.fillStyle = `rgba(${colorPrimario}, ${0.25 + opacidad * 0.75})`;
        ctx.beginPath();
        ctx.arc(cx + p.x, cy + p.y, tamano, 0, Math.PI * 2);
        ctx.fill();
      });

      // Incrementar rotación (lenta y elegante)
      anguloY += 0.0025;
      anguloX += 0.0008;

      this.animacionId = requestAnimationFrame(dibujar);
    };

    dibujar();
  }

  protected alternarTema(): void {
    const nuevo = !this.esModoOscuro();
    this.esModoOscuro.set(nuevo);
    localStorage.setItem('tema-oscuro', String(nuevo));
  }

  protected irARecuperarPassword(event: Event): void {
    event.preventDefault();
    this.router.navigate(['/recuperar-password']);
  }

  protected alPerderFocoPassword(): void {
    this.passwordTocada.set(true);
  }

  protected alternarRecordar(valor: boolean): void {
    this.recordarUsuario.set(valor);
    if (!valor) {
      this.authService.olvidarCorreoRecordado();
    }
  }

  protected enviar(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }
    this.cargando.set(true);
    this.errorMensaje.set(null);
    const valores = this.formulario.getRawValue();
    this.authService.login(valores).subscribe({
      next: () => {
        this.cargando.set(false);
        if (this.recordarUsuario()) {
          this.authService.recordarCorreo(valores.correoCorporativo);
        } else {
          this.authService.olvidarCorreoRecordado();
        }
        this.router.navigateByUrl('/inicio');
      },
      error: (error) => {
        this.cargando.set(false);
        this.errorMensaje.set(error?.error?.mensaje ?? 'Ocurrió un error al iniciar sesión.');
      }
    });
  }
}