// ============================================================
// REEMPLAZA: src/app/features/transacciones/mi-transaccion/mi-transaccion.ts
// ============================================================
//
// Cambio de esta entrega (2 dic 2026): el panel de detalle (offcanvas)
// mostraba "comprobantes": [] siempre vacío, aunque el comprobante SÍ
// estuviera guardado en la base de datos. Causa: tanto abrirDetalle()
// como el refresco dentro de cargar() asignaban directamente la fila
// que viene de transaccionesService.listar() — y ese endpoint (GET
// /transacciones) usa, del lado del backend, MapearAResponseSinComprobantes
// a propósito (para no cargar comprobantes de cada fila en un listado
// grande). Por diseño, solo GET /transacciones/{id} (obtenerPorId) trae
// el arreglo de comprobantes completo.
//
// Fix: abrirDetalle() ahora llama a obtenerPorId(transaccion.id) para
// obtener la versión completa antes de mostrarla en el panel, y el
// refresco dentro de cargar() hace lo mismo en vez de buscar la fila
// en el arreglo del listado. Nada más cambió de este archivo.
//
// Cambio de esta entrega (3 dic 2026): bloque de 5 indicadores (Cuenta
// Individual, Gastado, Saldo, Excedente Comprobado, Remanente) debajo del
// título "Mi transacción", alimentado por el nuevo
// GET /transacciones/mi-resumen (ObtenerMiResumen() del servicio). Se
// recarga junto con la tabla en cargar() y tras crear una nueva solicitud,
// para que los montos siempre reflejen el estado más reciente.
// ============================================================

import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CurrencyPipe, DatePipe, NgClass } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatDialog } from '@angular/material/dialog';
import { TransaccionesService } from '../../../core/services/transacciones';
import { AuthService } from '../../../core/services/auth';
import { Transaccion, TransaccionHistorial, ResumenMensual } from '../../../core/models/transaccion.models';
import { TransaccionCrearDialog } from '../../../shared/transaccion-crear-dialog/transaccion-crear-dialog';
import { TransaccionDetalle } from '../../../shared/transaccion-detalle/transaccion-detalle';

@Component({
  selector: 'app-mi-transaccion',
  imports: [
    CurrencyPipe,
    DatePipe,
    NgClass,
    MatButtonModule,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatIconModule,
    MatTooltipModule,
    MatProgressSpinnerModule,
    MatSidenavModule,
    TransaccionDetalle
  ],
  templateUrl: './mi-transaccion.html',
  styleUrl: './mi-transaccion.scss'
})
export class MiTransaccion implements OnInit {
  private readonly transaccionesService = inject(TransaccionesService);
  private readonly authService = inject(AuthService);
  private readonly dialog = inject(MatDialog);

  protected readonly usuario = this.authService.usuario;

  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly transacciones = signal<Transaccion[]>([]);

  // ===== Indicadores de "Mi transacción" (mes en curso) =====
  protected readonly resumenMensual = signal<ResumenMensual | null>(null);

  protected readonly columnas = [
    'id', 'tipoTransaccion', 'estado', 'montoSolicitado', 'montoDepositado',
    'fechaCreacion', 'fechaDeposito', 'acciones'
  ];

  // ===== Orden y paginación (mismo patrón que transacciones-admin) =====
  protected readonly orden = signal<{ active: string; direction: 'asc' | 'desc' | '' }>({ active: '', direction: '' });
  protected readonly paginaActual = signal(0);
  protected readonly tamanoPagina = 10;

  protected readonly transaccionesOrdenadas = computed(() => {
    const { active, direction } = this.orden();
    const lista = [...this.transacciones()];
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
      if (valorA < valorB) return -1 * factor;
      if (valorA > valorB) return 1 * factor;
      return 0;
    });
  });

  protected readonly transaccionesPaginadas = computed(() => {
    const inicio = this.paginaActual() * this.tamanoPagina;
    return this.transaccionesOrdenadas().slice(inicio, inicio + this.tamanoPagina);
  });

  // La "activa" es la más reciente que no esté Comprobada/Cerrada/Cancelada
  // (mismo criterio que antes usaba esta pantalla, y que CrearAsync usa en
  // el backend para bloquear una nueva solicitud mientras haya una en curso).
  protected readonly transaccionActiva = computed(() => {
    return this.transacciones()
      .filter((t) => !['Comprobada', 'Cerrada', 'Cancelada'].includes(t.estado) &&
        !(t.estado === 'Rechazada' && t.permiteEditarYReenviar === false))
      .sort((a, b) => b.id - a.id)[0] ?? null;
  });

  // ===== Offcanvas de detalle =====
  // mode="side" (no "over"): el panel comparte el espacio con la tabla en
  // vez de taparla con un backdrop — la tabla sigue viva/manipulable con
  // el panel abierto (mismo comportamiento que Mendel). panelExpandido
  // alterna entre panel lateral (480px) y pantalla completa.
  protected readonly offcanvasAbierto = signal(false);
  protected readonly panelExpandido = signal(false);
  protected readonly transaccionSeleccionada = signal<Transaccion | null>(null);
  protected readonly historialSeleccionado = signal<TransaccionHistorial[]>([]);
  protected readonly cargandoHistorial = signal(false);

  ngOnInit(): void {
    this.cargar();
    this.cargarResumenMensual();
  }

  // Trae los 5 indicadores del mes en curso. Se llama junto con cargar()
  // y cada vez que una acción puede haber movido los montos (nueva
  // solicitud, o cualquier cambio reportado por el detalle: aprobar,
  // depositar, comprobar, cancelar, etc.) — ver onDetalleActualizado()
  // y nuevaTransaccion() más abajo.
  private cargarResumenMensual(): void {
    this.transaccionesService.obtenerMiResumen().subscribe({
      next: (resumen) => this.resumenMensual.set(resumen),
      error: () => this.resumenMensual.set(null)
    });
  }

  protected cargar(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);

    this.transaccionesService.listar().subscribe({
      next: (transacciones) => {
        this.transacciones.set(transacciones);
        this.cargando.set(false);

        // Si el offcanvas está abierto mostrando una transacción, refresca
        // sus datos (por si una acción la acaba de cambiar de estado).
        // Se usa obtenerPorId (no la fila del listado) porque solo ese
        // endpoint trae el arreglo de comprobantes completo — ver nota
        // arriba del archivo.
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
        this.errorMensaje.set('No se pudo cargar tu listado de transacciones.');
        this.cargando.set(false);
      }
    });
  }

  // Trae la versión completa (con comprobantes) de una transacción y la
  // deja como seleccionada en el panel. Usado tanto al abrir el detalle
  // como al refrescarlo tras una acción.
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

  protected abrirDetalle(transaccion: Transaccion): void {
    // Se asigna de inmediato la fila del listado para que el panel abra
    // sin esperar al segundo round-trip (así se ven montos/estado al
    // instante), y refrescarSeleccionada() la reemplaza enseguida con la
    // versión completa que sí trae comprobantes.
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

  protected onDetalleActualizado(): void {
    this.cargar();
    this.cargarResumenMensual();
  }

  protected nuevaTransaccion(): void {
    const dialogRef = this.dialog.open(TransaccionCrearDialog, {
      width: '560px',
      maxWidth: '95vw'
    });

    dialogRef.afterClosed().subscribe((creada) => {
      if (creada) {
        this.cargar();
        this.cargarResumenMensual();
      }
    });
  }

  protected ordenarPor(sort: Sort): void {
    this.orden.set({ active: sort.active, direction: sort.direction });
  }

  protected cambiarPagina(evento: PageEvent): void {
    this.paginaActual.set(evento.pageIndex);
  }

  protected etiquetaEstado(estado: string): string {
    const etiquetas: Record<string, string> = {
      Solicitada: 'Solicitada',
      Aprobada: 'Aprobada',
      Depositada: 'Depositada',
      Comprobada: 'Comprobada',
      Cerrada: 'Cerrada',
      Rechazada: 'Rechazada',
      PendienteCatalogoSat: 'Pendiente de catálogo SAT',
      SaldoPendiente: 'Saldo pendiente de comprobar',
      // Corrección (8 dic 2026): antes "Bloqueada: descuento de nómina" —
      // se homologa a "Descuento" en las 4 vistas que lo mostraban distinto.
      Descuento: 'Descuento',
      Cancelada: 'Eliminada',
      // Caso 4, punto 5 (7 dic 2026).
      Reactivar: 'Reactivación solicitada'
    };
    return etiquetas[estado] ?? estado;
  }

  protected claseEstado(estado: string): string {
    const clases: Record<string, string> = {
      Solicitada: 'estado-solicitada',
      Aprobada: 'estado-aprobada',
      Depositada: 'estado-depositada',
      Comprobada: 'estado-comprobada',
      Cerrada: 'estado-cerrada',
      Rechazada: 'estado-rechazada',
      PendienteCatalogoSat: 'estado-pendientecatalogosat',
      SaldoPendiente: 'estado-saldopendiente',
      Descuento: 'estado-descuento',
      Cancelada: 'estado-cancelada',
      // Caso 4, punto 5 (7 dic 2026).
      Reactivar: 'estado-reactivar'
    };
    return clases[estado] ?? '';
  }
}
