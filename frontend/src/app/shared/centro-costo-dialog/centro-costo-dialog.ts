// ============================================================
// ARCHIVO NUEVO — crear en:
// src/app/shared/centro-costo-dialog/centro-costo-dialog.ts
// (misma carpeta donde viven proyecto-dialog, banco-dialog, etc.)
// ============================================================

import { Component, OnInit, inject, signal, computed, effect } from '@angular/core';
import { FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatRadioModule } from '@angular/material/radio';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatNativeDateModule } from '@angular/material/core';
import { CatalogosService } from '../../core/services/catalogos';
import { UsuariosService } from '../../core/services/usuarios';
import { MarcaAdmin, ProyectoAdmin, CentroCostoAdmin } from '../../core/models/catalogo.models';
import { Usuario } from '../../core/models/usuario.models';
import { inicializarMontoControl, manejarTecleoMonto, montoControlANumero } from '../../core/utils/monto-input.util';

export interface CentroCostoDialogData {
  centroCostoId?: number;
}

const MAX_USUARIOS = 15;

@Component({
  selector: 'app-centro-costo-dialog',
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatTooltipModule,
    MatRadioModule,
    MatDatepickerModule,
    MatNativeDateModule
  ],
  templateUrl: './centro-costo-dialog.html',
  styleUrl: './centro-costo-dialog.scss'
})
export class CentroCostoDialog implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly catalogosService = inject(CatalogosService);
  private readonly usuariosService = inject(UsuariosService);
  private readonly dialogRef = inject(MatDialogRef<CentroCostoDialog>);
  protected readonly data = inject<CentroCostoDialogData>(MAT_DIALOG_DATA);

  protected readonly esEdicion = this.data.centroCostoId != null;

  protected readonly marcas = signal<MarcaAdmin[]>([]);
  protected readonly proyectosDeLaMarca = signal<ProyectoAdmin[]>([]);
  protected readonly usuariosDisponibles = signal<Usuario[]>([]);
  protected readonly cargando = signal(true);
  protected readonly guardando = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);

  protected readonly formulario = this.fb.nonNullable.group({
    nombre: ['', [Validators.required]],
    codigo: [''],
    marcaId: new FormControl<number | null>(null, [Validators.required]),
    proyectoIdOpcional: new FormControl<number | null>(null),
    tipoCiclo: new FormControl<'RecurrenteMensual' | 'UnicoUso'>('RecurrenteMensual', { nonNullable: true }),
    fechaInicioCiclo: new FormControl<Date | null>(null),
    fechaFinCiclo: new FormControl<Date | null>(null),
    responsableUsuarioId: new FormControl<number | null>(null)
  });

  private crearFilaAsignacion(): FormGroup<{
    usuarioId: FormControl<number | null>;
    cuotaIndividual: FormControl<string>;
  }> {
    const fila = this.fb.nonNullable.group({
      usuarioId: new FormControl<number | null>(null, [Validators.required]),
      cuotaIndividual: new FormControl('', { nonNullable: true, validators: [Validators.required] })
    });
    // Registra el control en el helper de monto desde que nace la fila
    // (vacío), para que el patrón type-to-replace funcione desde el
    // primer dígito aunque la fila nunca haya tenido un valor precargado.
    inicializarMontoControl(fila.controls.cuotaIndividual, null);
    return fila;
  }

  protected readonly asignaciones = this.fb.array([this.crearFilaAsignacion()]);

  // Signal reactivo a los cambios del FormArray, para recalcular sumas en vivo
  private readonly asignacionesValor = toSignal(this.asignaciones.valueChanges, {
    initialValue: this.asignaciones.getRawValue()
  });

  protected readonly presupuestoTotalControl = new FormControl<string>('', { nonNullable: true, validators: [Validators.required] });
  private readonly presupuestoTotalValor = toSignal(this.presupuestoTotalControl.valueChanges, {
    initialValue: this.presupuestoTotalControl.value
  });

  // ----- Formato de moneda -----
  // Cambio de esta entrega (5 dic 2026, feedback por video del usuario):
  // "Presupuesto total" y "Cuota individual" ahora usan el patrón
  // "type-to-replace" (clic no hace nada; al teclear un dígito se borra
  // todo y se escribe el número nuevo desde cero) — mismo helper que
  // transaccion-depositar-dialog y transaccion-aprobar-rechazar-dialog.
  // Ver core/utils/monto-input.util.ts para el detalle de cómo funciona.

  // Único manejador de teclado para cualquier campo de monto de este
  // diálogo (Presupuesto total o una fila de Cuota individual).
  protected manejarTecleoMontoCampo(control: FormControl<string>, evento: KeyboardEvent): void {
    manejarTecleoMonto(control, evento);
  }

  protected readonly sumaCuotas = computed(() => {
    void this.asignacionesValor(); // dependencia explícita
    return this.asignaciones.controls.reduce(
      (acc, fila) => acc + montoControlANumero(fila.controls.cuotaIndividual),
      0
    );
  });

  protected readonly presupuestoTotal = computed(() => {
    void this.presupuestoTotalValor(); // dependencia explícita
    return montoControlANumero(this.presupuestoTotalControl);
  });

  protected readonly cuadraSuma = computed(() => {
    const total = this.presupuestoTotal();
    if (!total) {
      return true; // no valides en falso mientras el usuario no ha capturado el presupuesto
    }
    return Math.abs(this.sumaCuotas() - total) < 0.005;
  });

  protected readonly esUnicoUso = computed(() => this.formulario.controls.tipoCiclo.value === 'UnicoUso');

  protected readonly marcaSeleccionadaId = toSignal(this.formulario.controls.marcaId.valueChanges, {
    initialValue: this.formulario.controls.marcaId.value
  });

  // Usuarios elegibles: ACTIVOS, de la marca seleccionada, y sin otro centro de
  // costo asignado (si estamos editando, los que ya pertenecen a ESTE centro sí cuentan)
  protected readonly usuariosElegibles = computed(() => {
    const marcaId = this.marcaSeleccionadaId();
    if (!marcaId) {
      return [];
    }
    return this.usuariosDisponibles().filter(
      (u) =>
        u.activo &&
        u.marcaId === marcaId &&
        (u.centroCostoId == null || u.centroCostoId === this.data.centroCostoId)
    );
  });

  // Mensaje informativo cuando no hay nadie que se pueda asignar (ayuda a
  // entender por qué el selector de usuario aparece vacío)
  protected readonly sinUsuariosDisponibles = computed(
    () => this.marcaSeleccionadaId() != null && this.usuariosElegibles().length === 0
  );

  constructor() {
    // Registra presupuestoTotalControl en el helper desde el arranque
    // (vacío), para "Nuevo centro de costo"; precargarFormulario() lo
    // vuelve a inicializar con el valor real cuando es edición.
    inicializarMontoControl(this.presupuestoTotalControl, null);

    // Cada vez que cambia la marca seleccionada, recarga los proyectos de esa marca
    // y limpia el proyecto elegido si ya no pertenece a la nueva marca.
    effect(() => {
      const marcaId = this.marcaSeleccionadaId();
      if (!marcaId) {
        this.proyectosDeLaMarca.set([]);
        return;
      }
      this.catalogosService.listarProyectosAdmin(marcaId).subscribe({
        next: (proyectos) => this.proyectosDeLaMarca.set(proyectos),
        error: () => this.proyectosDeLaMarca.set([])
      });
    });
  }

  ngOnInit(): void {
    this.catalogosService.listarMarcasAdmin().subscribe({
      next: (marcas) => {
        this.marcas.set(marcas);
        this.cargarUsuariosYContinuar();
      },
      error: () => {
        this.errorMensaje.set('No se pudieron cargar las marcas.');
        this.cargando.set(false);
      }
    });
  }

  private cargarUsuariosYContinuar(): void {
    this.usuariosService.listar().subscribe({
      next: (usuarios) => {
        this.usuariosDisponibles.set(usuarios);

        if (!this.esEdicion) {
          this.cargando.set(false);
          return;
        }

        this.catalogosService.listarCentrosCostoAdmin().subscribe({
          next: (centros) => {
            const centro = centros.find((c) => c.id === this.data.centroCostoId);
            if (!centro) {
              this.errorMensaje.set('No se encontró el centro de costo.');
              this.cargando.set(false);
              return;
            }
            this.precargarFormulario(centro);
            this.cargando.set(false);
          },
          error: () => {
            this.errorMensaje.set('No se pudo cargar la información del centro de costo.');
            this.cargando.set(false);
          }
        });
      },
      error: () => {
        this.errorMensaje.set('No se pudieron cargar los usuarios.');
        this.cargando.set(false);
      }
    });
  }

  private precargarFormulario(centro: CentroCostoAdmin): void {
    this.formulario.patchValue({
      nombre: centro.nombre,
      codigo: centro.codigo ?? '',
      marcaId: centro.marcaId,
      tipoCiclo: centro.tipoCiclo,
      fechaInicioCiclo: centro.fechaInicioCiclo ? new Date(centro.fechaInicioCiclo) : null,
      fechaFinCiclo: centro.fechaFinCiclo ? new Date(centro.fechaFinCiclo) : null,
      responsableUsuarioId: centro.responsableUsuarioId
    });
    inicializarMontoControl(this.presupuestoTotalControl, centro.presupuestoTotal);

    // proyectoIdOpcional se asigna después de que el effect() cargue los
    // proyectos de la marca, para que el <mat-select> tenga la opción disponible
    this.catalogosService.listarProyectosAdmin(centro.marcaId).subscribe((proyectos) => {
      this.proyectosDeLaMarca.set(proyectos);
      this.formulario.controls.proyectoIdOpcional.setValue(centro.proyectoId);
    });

    this.asignaciones.clear();
    for (const asignado of centro.usuariosAsignados) {
      const fila = this.crearFilaAsignacion();
      fila.controls.usuarioId.setValue(asignado.usuarioId);
      inicializarMontoControl(fila.controls.cuotaIndividual, asignado.cuotaIndividual);
      this.asignaciones.push(fila);
    }
    if (this.asignaciones.length === 0) {
      this.asignaciones.push(this.crearFilaAsignacion());
    }
  }

  protected agregarUsuario(): void {
    if (this.asignaciones.length >= MAX_USUARIOS) {
      return;
    }
    this.asignaciones.push(this.crearFilaAsignacion());
  }

  protected eliminarUsuario(indice: number): void {
    if (this.asignaciones.length <= 1) {
      return;
    }
    this.asignaciones.removeAt(indice);
  }

  // Un usuario ya elegido en otra fila no debe repetirse en el selector de las demás
  protected usuarioYaElegidoEnOtraFila(usuarioId: number, indiceActual: number): boolean {
    return this.asignaciones.controls.some(
      (fila, i) => i !== indiceActual && fila.controls.usuarioId.value === usuarioId
    );
  }

  protected cancelar(): void {
    this.dialogRef.close(false);
  }

  protected guardar(): void {
    this.formulario.markAllAsTouched();
    this.presupuestoTotalControl.markAsTouched();
    this.asignaciones.markAllAsTouched();

    if (this.formulario.invalid || this.presupuestoTotalControl.invalid || this.asignaciones.invalid) {
      return;
    }

    if (this.esUnicoUso()) {
      const { fechaInicioCiclo, fechaFinCiclo } = this.formulario.getRawValue();
      if (!fechaInicioCiclo || !fechaFinCiclo) {
        this.errorMensaje.set('Para un centro de costo de Único uso, Fecha inicio y Fecha fin son obligatorias.');
        return;
      }
      if (fechaFinCiclo <= fechaInicioCiclo) {
        this.errorMensaje.set('La Fecha fin debe ser posterior a la Fecha inicio.');
        return;
      }
    }

    if (this.presupuestoTotal() <= 0) {
      this.errorMensaje.set('El presupuesto total debe ser mayor a 0.');
      return;
    }

    const hayCuotaEnCero = this.asignaciones.controls.some(
      (fila) => montoControlANumero(fila.controls.cuotaIndividual) <= 0
    );
    if (hayCuotaEnCero) {
      this.errorMensaje.set('Todas las cuotas individuales deben ser mayores a 0.');
      return;
    }

    if (!this.cuadraSuma()) {
      this.errorMensaje.set(
        `La suma de las cuotas individuales ($${this.sumaCuotas().toFixed(2)}) debe ser igual al presupuesto total ($${this.presupuestoTotal().toFixed(2)}).`
      );
      return;
    }

    const idsRepetidos = new Set<number>();
    const idsVistos = new Set<number>();
    for (const fila of this.asignaciones.controls) {
      const id = fila.controls.usuarioId.value;
      if (id == null) continue;
      if (idsVistos.has(id)) idsRepetidos.add(id);
      idsVistos.add(id);
    }
    if (idsRepetidos.size > 0) {
      this.errorMensaje.set('No puedes asignar el mismo usuario más de una vez.');
      return;
    }

    this.errorMensaje.set(null);
    this.guardando.set(true);

    const valores = this.formulario.getRawValue();
    const payload = {
      nombre: valores.nombre,
      codigo: valores.codigo || null,
      marcaId: valores.marcaId!,
      proyectoId: valores.proyectoIdOpcional,
      presupuestoTotal: montoControlANumero(this.presupuestoTotalControl),
      tipoCiclo: valores.tipoCiclo,
      fechaInicioCiclo: this.esUnicoUso() && valores.fechaInicioCiclo ? this.aFechaISO(valores.fechaInicioCiclo) : null,
      fechaFinCiclo: this.esUnicoUso() && valores.fechaFinCiclo ? this.aFechaISO(valores.fechaFinCiclo) : null,
      responsableUsuarioId: valores.responsableUsuarioId,
      usuariosAsignados: this.asignaciones.controls.map((fila) => ({
        usuarioId: fila.controls.usuarioId.value!,
        cuotaIndividual: montoControlANumero(fila.controls.cuotaIndividual)
      }))
    };

    const peticion = this.esEdicion
      ? this.catalogosService.actualizarCentroCosto(this.data.centroCostoId!, payload)
      : this.catalogosService.crearCentroCosto(payload);

    peticion.subscribe({
      next: () => {
        this.guardando.set(false);
        this.dialogRef.close(true);
      },
      error: (err) => {
        this.guardando.set(false);
        this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo guardar el centro de costo.');
      }
    });
  }

  private aFechaISO(fecha: Date): string {
    const y = fecha.getFullYear();
    const m = String(fecha.getMonth() + 1).padStart(2, '0');
    const d = String(fecha.getDate()).padStart(2, '0');
    return `${y}-${m}-${d}`;
  }
}
