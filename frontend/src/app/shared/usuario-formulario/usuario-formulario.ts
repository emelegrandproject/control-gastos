// ============================================================
// REEMPLAZA el archivo existente en:
// src/app/shared/usuario-formulario/usuario-formulario.ts
// ============================================================
// Cambios de esta entrega (1 dic 2026):
// - Se elimina el campo/control "presupuestoMensual" por completo (ya
//   no existe en Usuario; el presupuesto real viene de Centro de Costo
//   + Cuota individual).
// - companiaId y marcaId SE QUEDAN en el formulario como controles de
//   UI (cascada visual Compañía -> Marca -> Proyecto, para facilitar
//   encontrar el proyecto correcto), pero YA NO se envían al backend:
//   el payload de crear()/actualizar() ahora solo manda proyectoId.
// - precargarFormulario ya no recibe companiaId/marcaId del backend
//   (el DTO de detalle los sigue exponiendo, pero derivados); se usan
//   igual para resolver la cascada visual al editar.
// - Nada más cambia: validadores, formateo de tarjeta, reglas de
//   contraseña y el resto de la lógica quedan tal cual.
// ============================================================

import { Component, EventEmitter, Input, OnChanges, Output, inject, signal, computed } from '@angular/core';
import {
  FormBuilder,
  FormControl,
  ReactiveFormsModule,
  Validators,
  AbstractControl,
  ValidationErrors
} from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { forkJoin } from 'rxjs';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { UsuariosService } from '../../core/services/usuarios';
import { CatalogosService } from '../../core/services/catalogos';
import { CompaniaCatalogo, RolCatalogo, MarcaCatalogo, ProyectoCatalogo, BancoCatalogo } from '../../core/models/catalogo.models';
import { UsuarioDetalle } from '../../core/models/usuario.models';

export type ModoUsuarioFormulario = 'alta' | 'edicion';

@Component({
  selector: 'app-usuario-formulario',
  imports: [
    ReactiveFormsModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './usuario-formulario.html',
  styleUrl: './usuario-formulario.scss'
})
export class UsuarioFormulario implements OnChanges {
  private readonly fb = inject(FormBuilder);
  private readonly usuariosService = inject(UsuariosService);
  private readonly catalogosService = inject(CatalogosService);

  @Input({ required: true }) modo!: ModoUsuarioFormulario;
  // Solo se usa en modo 'edicion'.
  @Input() usuarioId?: number;

  // Emitido cuando se guarda con éxito (alta o edición) — el padre
  // (usuarios/listado) recarga el listado y cierra el panel.
  @Output() guardado = new EventEmitter<void>();
  @Output() cancelado = new EventEmitter<void>();

  protected readonly esAlta = computed(() => this.modo === 'alta');

  protected readonly companias = signal<CompaniaCatalogo[]>([]);
  protected readonly roles = signal<RolCatalogo[]>([]);
  protected readonly marcas = signal<MarcaCatalogo[]>([]);
  protected readonly proyectos = signal<ProyectoCatalogo[]>([]);
  protected readonly bancos = signal<BancoCatalogo[]>([]);

  protected readonly cargando = signal(true);
  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);

  protected readonly mostrarPassword = signal(false);

  // companiaId/marcaId son solo para la cascada visual (ayudan a
  // encontrar el proyecto correcto); no se envían al backend, que solo
  // recibe proyectoId. Mismos campos para ambos modos; 'password' solo
  // se valida/envía en 'alta' (en 'edicion' el control existe pero se
  // deshabilita y se ignora al guardar, igual que antes no existía en
  // el dialog de editar).
  protected readonly formulario = this.fb.nonNullable.group({
    nombreCompleto: ['', [Validators.required]],
    correoCorporativo: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[-_$#.*]).{7,21}$/)]],
    rolId: new FormControl<number | null>(null, [Validators.required]),
    companiaId: new FormControl<number | null>(null, [Validators.required]),
    marcaId: new FormControl<number | null>({ value: null, disabled: true }, [Validators.required]),
    proyectoId: new FormControl<number | null>({ value: null, disabled: true }, [Validators.required]),
    bancoId: new FormControl<number | null>(null, [Validators.required]),
    numeroCuenta: ['', [Validators.required, Validators.pattern(/^\d{10}$/)]],
    clabeInterbancaria: ['', [Validators.required, Validators.pattern(/^\d{18}$/)]],
    numeroTarjeta: ['', [Validators.required, Validators.pattern(/^\d{4} \d{4} \d{4} \d{4}$/)]],
    jobCandidateId: new FormControl<number | null>(null)
  });

  /** Banco seleccionado actualmente, para mostrar su logo junto al campo de tarjeta. */
  protected readonly bancoIdValor = toSignal(this.formulario.controls.bancoId.valueChanges, { initialValue: null });
  protected readonly bancoSeleccionado = computed(() => {
    const id = this.bancoIdValor();
    return id == null ? null : this.bancos().find((b) => b.id === id) ?? null;
  });

  // ===== Reglas de contraseña en vivo (solo aplica en modo alta) =====

  protected readonly passwordValor = toSignal(this.formulario.controls.password.valueChanges, { initialValue: '' });

  protected readonly criterios = computed(() => {
    const valor = this.passwordValor();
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

  protected readonly caracterNoPermitido = computed(() => /[^A-Za-z0-9\-_$#.*]/.test(this.passwordValor()));

  private cascadaConfigurada = false;

  ngOnChanges(): void {
    if (!this.cascadaConfigurada) {
      this.configurarCascada();
      this.cascadaConfigurada = true;
    }

    if (this.modo === 'alta') {
      this.formulario.controls.password.addValidators(Validators.required);
      this.formulario.controls.password.updateValueAndValidity({ emitEvent: false });
      this.cargarCatalogosAlta();
    } else {
      // En edición la contraseña no aplica: se quita el required y se
      // deshabilita por completo (no se toca ni se envía al guardar).
      this.formulario.controls.password.clearValidators();
      this.formulario.controls.password.disable({ emitEvent: false });
      this.formulario.controls.password.updateValueAndValidity({ emitEvent: false });
      if (this.usuarioId != null) {
        this.cargarDatosEdicion(this.usuarioId);
      }
    }
  }

  private configurarCascada(): void {
    this.formulario.controls.companiaId.valueChanges.subscribe((companiaId) => {
      this.formulario.controls.marcaId.reset(null);
      this.formulario.controls.proyectoId.reset(null);
      this.proyectos.set([]);
      this.formulario.controls.proyectoId.disable();

      if (companiaId == null) {
        this.marcas.set([]);
        this.formulario.controls.marcaId.disable();
        return;
      }

      this.formulario.controls.marcaId.enable();
      this.catalogosService.listarMarcas(companiaId).subscribe({
        next: (marcas) => this.marcas.set(marcas),
        error: () => this.errorMensaje.set('No se pudieron cargar las marcas de esa compañía.')
      });
    });

    this.formulario.controls.marcaId.valueChanges.subscribe((marcaId) => {
      this.formulario.controls.proyectoId.reset(null);

      if (marcaId == null) {
        this.proyectos.set([]);
        this.formulario.controls.proyectoId.disable();
        return;
      }

      this.formulario.controls.proyectoId.enable();
      this.catalogosService.listarProyectos(marcaId).subscribe({
        next: (proyectos) => this.proyectos.set(proyectos),
        error: () => this.errorMensaje.set('No se pudieron cargar los proyectos de esa marca.')
      });
    });
  }

  private cargarCatalogosAlta(): void {
    this.cargando.set(true);

    forkJoin({
      companias: this.catalogosService.listarCompanias(),
      roles: this.catalogosService.listarRoles(),
      bancos: this.catalogosService.listarBancos()
    }).subscribe({
      next: ({ companias, roles, bancos }) => {
        this.companias.set(companias);
        this.roles.set(roles);
        this.bancos.set(bancos);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudieron cargar los catálogos. Intenta recargar la página.');
        this.cargando.set(false);
      }
    });
  }

  private cargarDatosEdicion(usuarioId: number): void {
    this.cargando.set(true);

    forkJoin({
      companias: this.catalogosService.listarCompanias(),
      roles: this.catalogosService.listarRoles(),
      bancos: this.catalogosService.listarBancos(),
      usuario: this.usuariosService.obtenerDetalle(usuarioId)
    }).subscribe({
      next: ({ companias, roles, bancos, usuario }) => {
        this.companias.set(companias);
        this.roles.set(roles);
        this.bancos.set(bancos);
        this.precargarFormulario(usuario);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar la información del usuario.');
        this.cargando.set(false);
      }
    });
  }

  private precargarFormulario(usuario: UsuarioDetalle): void {
    this.formulario.patchValue({
      nombreCompleto: usuario.nombreCompleto,
      correoCorporativo: usuario.correoCorporativo,
      rolId: usuario.rolId,
      bancoId: usuario.bancoId,
      numeroCuenta: usuario.numeroCuenta,
      clabeInterbancaria: usuario.clabeInterbancaria,
      numeroTarjeta: (usuario.numeroTarjeta ?? '').replace(/(.{4})/g, '$1 ').trim(),
      jobCandidateId: usuario.jobCandidateId
    });

    // companiaId/marcaId/proyectoId del detalle solo se usan para
    // precargar la cascada visual; el backend ya los deriva de
    // Proyecto, pero aquí siguen sirviendo para que el formulario abra
    // con los 3 selects alineados al proyecto real del usuario.
    this.catalogosService.listarMarcas(usuario.companiaId).subscribe({
      next: (marcas) => {
        this.marcas.set(marcas);
        this.formulario.controls.marcaId.enable();

        this.catalogosService.listarProyectos(usuario.marcaId).subscribe({
          next: (proyectos) => {
            this.proyectos.set(proyectos);
            this.formulario.controls.proyectoId.enable();

            this.formulario.patchValue(
              {
                companiaId: usuario.companiaId,
                marcaId: usuario.marcaId,
                proyectoId: usuario.proyectoId
              },
              { emitEvent: false }
            );

            this.cargando.set(false);
          },
          error: () => {
            this.errorMensaje.set('No se pudieron cargar los proyectos de esa marca.');
            this.cargando.set(false);
          }
        });
      },
      error: () => {
        this.errorMensaje.set('No se pudieron cargar las marcas de esa compañía.');
        this.cargando.set(false);
      }
    });
  }

  protected soloDigitos(control: FormControl<string>, evento: Event): void {
    const input = evento.target as HTMLInputElement;
    const valorLimpio = input.value.replace(/\D/g, '');
    if (valorLimpio !== input.value) {
      control.setValue(valorLimpio);
    }
  }

  /** Formatea el número de tarjeta agregando un espacio automático cada 4 dígitos, máximo 16 dígitos. */
  protected formatearNumeroTarjeta(evento: Event): void {
    const input = evento.target as HTMLInputElement;
    const soloDigitos = input.value.replace(/\D/g, '').slice(0, 16);
    const conEspacios = soloDigitos.replace(/(.{4})/g, '$1 ').trim();
    this.formulario.controls.numeroTarjeta.setValue(conEspacios, { emitEvent: false });
  }

  protected urlLogoBanco(): string | null {
    const banco = this.bancoSeleccionado();
    return banco ? this.catalogosService.urlArchivo(banco.logoUrl) : null;
  }

  protected guardar(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    this.errorMensaje.set(null);
    this.guardando.set(true);

    const valores = this.formulario.getRawValue();

    if (this.modo === 'alta') {
      this.usuariosService.crear({
        nombreCompleto: valores.nombreCompleto,
        correoCorporativo: valores.correoCorporativo,
        password: valores.password,
        rolId: valores.rolId!,
        proyectoId: valores.proyectoId!,
        bancoId: valores.bancoId!,
        numeroCuenta: valores.numeroCuenta,
        clabeInterbancaria: valores.clabeInterbancaria,
        numeroTarjeta: valores.numeroTarjeta.replace(/\D/g, ''),
        jobCandidateId: valores.jobCandidateId
      }).subscribe({
        next: () => {
          this.guardando.set(false);
          this.guardado.emit();
        },
        error: (err) => {
          this.guardando.set(false);
          this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo crear el usuario.');
        }
      });
    } else {
      this.usuariosService.actualizar(this.usuarioId!, {
        nombreCompleto: valores.nombreCompleto,
        correoCorporativo: valores.correoCorporativo,
        rolId: valores.rolId!,
        proyectoId: valores.proyectoId!,
        bancoId: valores.bancoId!,
        numeroCuenta: valores.numeroCuenta,
        clabeInterbancaria: valores.clabeInterbancaria,
        numeroTarjeta: valores.numeroTarjeta.replace(/\D/g, ''),
        jobCandidateId: valores.jobCandidateId
      }).subscribe({
        next: () => {
          this.guardando.set(false);
          this.guardado.emit();
        },
        error: (err) => {
          this.guardando.set(false);
          this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo actualizar el usuario.');
        }
      });
    }
  }

  protected cancelar(): void {
    this.cancelado.emit();
  }
}
