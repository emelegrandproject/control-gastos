// ============================================================
// ARCHIVO ACTUALIZADO — reemplazar en:
// src/app/features/transacciones/transacciones-aprobador/transacciones-aprobador.ts
// ============================================================
//
// Pantalla de Aprobador (Coordinador/Ejecutivo): lista las solicitudes de
// su marca (el backend ya resuelve esto solo, vía MarcaIdActual en
// TransaccionesController.Listar — aquí no hace falta mandar marcaId).
//
// Cambio de esta entrega (6 dic 2026, unificación de diseño pedida tras
// la guía de pruebas UI Caso 2): se reemplaza la tabla simple + modal
// centrado de "ver detalle" por el MISMO patrón que ya usa
// transacciones-admin.ts — offcanvas lateral (mat-sidenav) con el
// componente compartido app-transaccion-detalle en modo soloLectura, más
// filtros de Usuario/Estatus derivados de lo que realmente existe entre
// las transacciones de esta marca (no listas fijas ni catálogo completo
// de usuarios — pedido explícito: "únicamente lee lo que está disponible
// en la base de datos"). Se quitan los indicadores de "Mi transacción"
// (Cuenta Individual, Gastado, etc.) — esos son exclusivos del Usuario.
//
// La acción de Aprobar/Rechazar se mantiene SIN CAMBIOS: sigue siendo el
// modal popup combinado (TransaccionAprobarRechazarDialog), abierto con
// el icono rate_review solo cuando a este Aprobador le toca actuar. El
// icono de ojo (nuevo) abre el offcanvas de solo-detalle para cualquier
// otro caso (Cerrada, Rechazada, Cancelada, Aprobada, o Solicitada cuando
// el Coordinador ya aprobó y solo falta el Ejecutivo — Task #183).
//
// Cambio de esta entrega (7 dic 2026, Caso 4 punto 5): nuevo icono
// "Solicitar reactivación" (lock_open), visible SOLO para el rol Aprobador
// Ejecutivo y SOLO en transacciones de su marca que estén en Estado =
// Descuento. Abre TransaccionSolicitarReactivacionDialog (motivo
// obligatorio), que llama a solicitarReactivacion() — la transacción pasa
// a Estado = Reactivar, en espera de Administrador/Finanzas.
//
// Corrección de esta entrega (22 dic 2026): el panel de detalle (offcanvas)
// mostraba "Comprobantes" siempre vacío, aunque el comprobante SÍ estuviera
// guardado en la base de datos. Misma causa que ya se había corregido en
// mi-transaccion.ts el 2 dic 2026 y en transacciones-admin.ts en esta misma
// entrega, pero que nunca se había replicado aquí: abrirDetalle() asignaba
// directamente la fila que viene de listarConFiltro({}) — y ese endpoint
// usa, del lado del backend, MapearAResponseSinComprobantes a propósito
// (para no cargar comprobantes de cada fila en un listado grande). Por
// diseño, solo GET /transacciones/{id} (obtenerPorId) trae el arreglo de
// comprobantes completo. Fix: abrirDetalle() ahora llama a
// obtenerPorId(transaccion.id) para obtener la versión completa antes de
// mostrarla en el panel, y el refresco dentro de cargarTransacciones()
// hace lo mismo en vez de tomar la fila ya sin comprobantes del nuevo
// listado — mismo patrón que mi-transaccion.ts y transacciones-admin.ts.

import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CurrencyPipe, DatePipe, NgClass } from '@angular/common';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { TransaccionesService } from '../../../core/services/transacciones';
import { AuthService } from '../../../core/services/auth';
import {
  Transaccion, TransaccionHistorial, EstadoTransaccion, ESTADO_TRANSACCION_A_NUMERO
} from '../../../core/models/transaccion.models';
import {
  TransaccionAprobarRechazarDialog,
  TransaccionAprobarRechazarDialogData
} from '../../../shared/transaccion-aprobar-rechazar-dialog/transaccion-aprobar-rechazar-dialog';
import {
  TransaccionSolicitarReactivacionDialog,
  TransaccionSolicitarReactivacionDialogData
} from '../../../shared/transaccion-solicitar-reactivacion-dialog/transaccion-solicitar-reactivacion-dialog';
import { TransaccionDetalle } from '../../../shared/transaccion-detalle/transaccion-detalle';

interface OpcionEstado {
  valor: EstadoTransaccion;
  etiqueta: string;
}

interface OpcionUsuario {
  id: number;
  nombre: string;
}

// Mismas etiquetas que usa transacciones-admin (opcionesEstado), para que
// el texto que ve el Aprobador sea idéntico al que ya conoce de ahí —
// pero aquí la LISTA de opciones mostradas se arma dinámicamente según lo
// que de verdad aparece entre sus transacciones (ver estadosDisponibles).
const ETIQUETAS_ESTADO: Record<EstadoTransaccion, string> = {
  Solicitada: 'Solicitada',
  Aprobada: 'Aprobada',
  Depositada: 'Depositada',
  Comprobada: 'Comprobada',
  Cerrada: 'Cerrada',
  Rechazada: 'Rechazada',
  PendienteCatalogoSat: 'Pendiente catálogo SAT',
  SaldoPendiente: 'Saldo pendiente',
  // Corrección (8 dic 2026): antes "Descuento de nómina" — se homologa a
  // "Descuento" en las 4 vistas que lo mostraban distinto.
  Descuento: 'Descuento',
  // Corrección (9 dic 2026): antes "Cancelada" — se homologa a "Eliminada"
  // en las 4 vistas (ya era así en mi-transaccion y en el componente
  // compartido transaccion-detalle). El estado interno sigue siendo
  // EstadoTransaccion.Cancelada — es solo la etiqueta de texto.
  Cancelada: 'Eliminada',
  // Caso 4, punto 5 (7 dic 2026).
  Reactivar: 'Reactivación solicitada'
};

@Component({
  selector: 'app-transacciones-aprobador',
  imports: [
    CurrencyPipe,
    DatePipe,
    NgClass,
    ReactiveFormsModule,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatButtonModule,
    MatIconModule,
    MatTooltipModule,
    MatProgressSpinnerModule,
    MatFormFieldModule,
    MatSelectModule,
    MatSidenavModule,
    MatDialogModule,
    TransaccionDetalle
  ],
  templateUrl: './transacciones-aprobador.html',
  styleUrl: './transacciones-aprobador.scss'
})
export class TransaccionesAprobador implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly transaccionesService = inject(TransaccionesService);
  private readonly authService = inject(AuthService);
  private readonly dialog = inject(MatDialog);

  // Task #185, 6 dic 2026: se agrega 'fechaAprobacion', misma columna que
  // ya existe en transacciones-admin.ts, para unificar el historial de
  // fechas de aprobación entre ambas tablas.
  protected readonly columnas = [
    'id', 'usuario', 'tipoTransaccion', 'estado', 'montoSolicitado',
    'excedePresupuesto', 'fechaCreacion', 'fechaAprobacion', 'acciones'
  ];

  // Todas las transacciones de la marca (sin filtrar por estado) — se
  // cargan una sola vez y de ahí se derivan tanto las opciones de los
  // filtros (estadosDisponibles/usuariosDisponibles) como la lista
  // filtrada que se muestra (transaccionesFiltradas). Filtrar client-side
  // en vez de volver a pedir al backend por cada cambio de filtro es el
  // mismo criterio que ya usa transacciones-admin para el buscador.
  protected readonly todasLasTransacciones = signal<Transaccion[]>([]);

  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly orden = signal<Sort>({ active: 'fechaCreacion', direction: 'desc' });

  protected readonly paginaActual = signal(0);
  protected readonly tamanoPagina = 20;

  protected readonly formulario = this.fb.nonNullable.group({
    estado: this.fb.control<EstadoTransaccion | null>('Solicitada'),
    usuarioId: this.fb.control<number | null>(null)
  });

  // Se leen directo de las señales del formulario (no toSignal) porque
  // basta con que el *ngModel/formControlName dispare detección de
  // cambios — igual de simple que mi-transaccion, sin necesitar
  // valueChanges para esta pantalla (no hay buscador de texto aquí).
  protected readonly estadoSeleccionado = signal<EstadoTransaccion | null>('Solicitada');
  protected readonly usuarioSeleccionado = signal<number | null>(null);

  // ===== Opciones de filtro: SOLO lo que existe entre las transacciones
  // de esta marca (pedido explícito, 6 dic 2026) — no la lista fija de
  // los 10 estados del enum ni el catálogo completo de usuarios. =====

  protected readonly estadosDisponibles = computed<OpcionEstado[]>(() => {
    const estados = new Set(this.todasLasTransacciones().map((t) => t.estado));
    return (Object.keys(ETIQUETAS_ESTADO) as EstadoTransaccion[])
      .filter((estado) => estados.has(estado))
      .map((valor) => ({ valor, etiqueta: ETIQUETAS_ESTADO[valor] }));
  });

  protected readonly usuariosDisponibles = computed<OpcionUsuario[]>(() => {
    const vistos = new Map<number, string>();
    for (const t of this.todasLasTransacciones()) {
      if (!vistos.has(t.usuarioId)) {
        vistos.set(t.usuarioId, t.usuario);
      }
    }
    return [...vistos.entries()]
      .map(([id, nombre]) => ({ id, nombre }))
      .sort((a, b) => a.nombre.localeCompare(b.nombre));
  });

  protected readonly transaccionesFiltradas = computed(() => {
    const estado = this.estadoSeleccionado();
    const usuarioId = this.usuarioSeleccionado();
    return this.todasLasTransacciones().filter((t) =>
      (!estado || t.estado === estado) &&
      (!usuarioId || t.usuarioId === usuarioId)
    );
  });

  protected readonly transaccionesOrdenadas = computed(() => {
    const { active, direction } = this.orden();
    const lista = [...this.transaccionesFiltradas()];
    if (!active || !direction) {
      return lista;
    }
    const factor = direction === 'asc' ? 1 : -1;
    return lista.sort((a, b) => {
      const valorA = a[active as keyof Transaccion];
      const valorB = b[active as keyof Transaccion];
      if (valorA == null || valorB == null) {
        return 0;
      }
      if (typeof valorA === 'number' && typeof valorB === 'number') {
        return (valorA - valorB) * factor;
      }
      return String(valorA).localeCompare(String(valorB)) * factor;
    });
  });

  protected readonly transaccionesPaginadas = computed(() => {
    const inicio = this.paginaActual() * this.tamanoPagina;
    return this.transaccionesOrdenadas().slice(inicio, inicio + this.tamanoPagina);
  });

  // ===== Offcanvas de detalle (solo lectura) — mismo patrón que
  // transacciones-admin.ts. =====
  protected readonly offcanvasAbierto = signal(false);
  protected readonly panelExpandido = signal(false);
  protected readonly transaccionSeleccionada = signal<Transaccion | null>(null);
  protected readonly historialSeleccionado = signal<TransaccionHistorial[]>([]);
  protected readonly cargandoHistorial = signal(false);

  ngOnInit(): void {
    this.cargarTransacciones();
  }

  protected cargarTransacciones(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);

    // Se piden TODAS las transacciones de la marca (sin filtro de estado
    // en la query): los filtros de Estatus/Usuario ahora se aplican
    // client-side, porque también se usan para calcular qué opciones
    // mostrar en esos mismos dropdowns (estadosDisponibles/usuariosDisponibles).
    // No se manda marcaId: TransaccionesController.Listar ya resuelve la
    // marca del aprobador autenticado (MarcaIdActual).
    this.transaccionesService.listarConFiltro({}).subscribe({
      next: (transacciones) => {
        this.todasLasTransacciones.set(transacciones);
        this.paginaActual.set(0);
        this.cargando.set(false);

        // Si el offcanvas está abierto mostrando una transacción, refresca
        // sus datos. Corrección (22 dic 2026): antes se tomaba directo la
        // fila del nuevo listado (transacciones.find(...)), que viene SIN
        // comprobantes (MapearAResponseSinComprobantes en el backend) — eso
        // borraba de golpe los comprobantes que sí se habían visto al abrir
        // el detalle. Ahora, igual que al abrir, se vuelve a pedir
        // obtenerPorId() para traer la versión completa.
        const seleccionada = this.transaccionSeleccionada();
        if (seleccionada) {
          const existeEnListado = transacciones.some((t) => t.id === seleccionada.id);
          if (existeEnListado) {
            this.refrescarSeleccionada(seleccionada.id);
          } else {
            this.cerrarOffcanvas();
          }
        }
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar el listado de solicitudes.');
        this.cargando.set(false);
      }
    });
  }

  // Trae la versión completa (con comprobantes) de una transacción y la
  // deja como seleccionada en el panel. Usado tanto al abrir el detalle
  // como al refrescarlo tras recargar el listado — mismo patrón que
  // mi-transaccion.ts y transacciones-admin.ts (corrección 22 dic 2026,
  // antes solo existía en mi-transaccion.ts).
  private refrescarSeleccionada(transaccionId: number): void {
    this.transaccionesService.obtenerPorId(transaccionId).subscribe({
      next: (transaccion) => {
        this.transaccionSeleccionada.set(transaccion);
        this.cargarHistorial(transaccion.id);
      },
      error: () => {
        this.cerrarOffcanvas();
      }
    });
  }

  private cargarHistorial(transaccionId: number): void {
    this.cargandoHistorial.set(true);
    this.transaccionesService.obtenerHistorial(transaccionId).subscribe({
      next: (historial) => {
        this.historialSeleccionado.set(historial);
        this.cargandoHistorial.set(false);
      },
      error: () => {
        this.historialSeleccionado.set([]);
        this.cargandoHistorial.set(false);
      }
    });
  }

  protected onCambioEstado(valor: EstadoTransaccion | null): void {
    this.estadoSeleccionado.set(valor);
    this.paginaActual.set(0);
  }

  protected onCambioUsuario(valor: number | null): void {
    this.usuarioSeleccionado.set(valor);
    this.paginaActual.set(0);
  }

  protected ordenarPor(sort: Sort): void {
    this.orden.set(sort);
    this.paginaActual.set(0);
  }

  protected cambiarPagina(evento: PageEvent): void {
    this.paginaActual.set(evento.pageIndex);
  }

  // true = al usuario actual todavía le corresponde Aprobar/Rechazar esta
  // transacción (icono rate_review, abre el modal popup).
  // Corrección Task #183 (6 dic 2026): si el rol actual es Coordinador y
  // YA aprobó (aprobadoPorCoordinador con valor), la transacción sigue en
  // 'Solicitada' esperando al Ejecutivo, pero al Coordinador ya NO le toca
  // actuar — ve el icono de ojo (ver detalle) en su lugar.
  protected puedeRevisar(transaccion: Transaccion): boolean {
    if (transaccion.estado !== 'Solicitada') {
      return false;
    }
    return !this.esCoordinadorQueYaAprobo(transaccion);
  }

  private esCoordinadorQueYaAprobo(transaccion: Transaccion): boolean {
    const rol = this.authService.usuario()?.rol;
    return rol === 'Aprobador Coordinador' && !!transaccion.aprobadoPorCoordinador;
  }

  protected revisar(transaccion: Transaccion): void {
    const dialogRef = this.dialog.open(TransaccionAprobarRechazarDialog, {
      width: '560px',
      maxWidth: '95vw',
      data: { transaccion } satisfies TransaccionAprobarRechazarDialogData
    });

    dialogRef.afterClosed().subscribe((resultado) => {
      if (resultado) {
        this.cargarTransacciones();
      }
    });
  }

  // ===== Caso 4, punto 5 (7 dic 2026): solicitar reactivación =====
  // Solo el Aprobador Ejecutivo de la marca puede solicitarla, y solo
  // sobre transacciones que están actualmente bloqueadas por descuento
  // de nómina (Estado = Descuento).
  // Corrección Caso 4 punto 5 (8 dic 2026): se agrega !transaccion.yaSolicitoReactivacion.
  // Antes solo miraba Estado === 'Descuento', así que tras un rechazo (la
  // transacción vuelve a Descuento) el icono reaparecía y permitía
  // solicitar de nuevo — regla acordada: solo 1 solicitud por transacción,
  // para siempre.
  protected puedeSolicitarReactivacion(transaccion: Transaccion): boolean {
    const rol = this.authService.usuario()?.rol;
    return rol === 'Aprobador Ejecutivo' && transaccion.estado === 'Descuento' && !transaccion.yaSolicitoReactivacion;
  }

  protected solicitarReactivacion(transaccion: Transaccion): void {
    const dialogRef = this.dialog.open(TransaccionSolicitarReactivacionDialog, {
      width: '520px',
      maxWidth: '95vw',
      data: { transaccion } satisfies TransaccionSolicitarReactivacionDialogData
    });

    dialogRef.afterClosed().subscribe((solicitada) => {
      if (solicitada) {
        this.cargarTransacciones();
      }
    });
  }

  // ===== Offcanvas de "ver detalle" (icono de ojo) — para cualquier
  // transacción donde ya NO le toca actuar al Aprobador: Cerrada,
  // Rechazada, Cancelada, Aprobada con ambas firmas, o Solicitada cuando
  // el Coordinador ya aprobó (Task #183). =====
  // Corrección (22 dic 2026): ahora llama a refrescarSeleccionada() en vez
  // de asignar la fila directamente, para traer los comprobantes completos
  // — mismo patrón que transacciones-admin.abrirDetalle().
  protected abrirDetalle(transaccion: Transaccion): void {
    this.transaccionSeleccionada.set(transaccion);
    this.historialSeleccionado.set([]);
    this.panelExpandido.set(false);
    this.offcanvasAbierto.set(true);
    this.refrescarSeleccionada(transaccion.id);
  }

  protected cerrarOffcanvas(): void {
    this.offcanvasAbierto.set(false);
    this.panelExpandido.set(false);
    this.transaccionSeleccionada.set(null);
    this.historialSeleccionado.set([]);
  }

  protected alternarExpandido(): void {
    this.panelExpandido.update((v) => !v);
  }

  protected etiquetaEstado(estado: string): string {
    return ETIQUETAS_ESTADO[estado as EstadoTransaccion] ?? estado;
  }

  protected claseEstado(estado: string): string {
    return `estado-${estado.toLowerCase()}`;
  }
}
