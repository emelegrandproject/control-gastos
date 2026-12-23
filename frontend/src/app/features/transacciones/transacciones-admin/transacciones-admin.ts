// ============================================================
// REEMPLAZA: src/app/features/transacciones/transacciones-admin/transacciones-admin.ts
// ============================================================
//
// Cambios de esta entrega (24 nov 2026):
// - Se agrega el mismo offcanvas lateral tipo Mendel que ya tiene
//   mi-transaccion (mat-sidenav modo "side", sin backdrop: la tabla
//   sigue viva/manipulable con el panel abierto, botón de expandir a
//   pantalla completa y botón de cerrar).
// - El ícono de detalle (ojo) se agrega a la columna Acciones, junto a
//   los botones que ya existían (Depositar / Reactivar).
// - El offcanvas usa el mismo componente reutilizable
//   app-transaccion-detalle (shared/transaccion-detalle), pero con
//   [soloLectura]="true" — Administrador/Finanzas puede VER el detalle
//   completo (montos, comprobantes, historial), pero NO ve los botones
//   de comprobar/editar/remanente/eliminar (esas acciones son del dueño
//   de la transacción, en mi-transaccion). Depositar/Reactivar siguen
//   siendo botones aparte en la columna Acciones de la tabla, como ya
//   estaban.
// - Todo lo demás (filtros, búsqueda, homologación visual) se conserva
//   exactamente igual a la entrega anterior.
//
// Cambio de esta entrega (5 dic 2026, guía de pruebas UI Caso 2, Task
// #180): se agrega la columna "excedePresupuesto" (misma que ya existe
// en transacciones-aprobador.ts/.html) justo después de "montoSolicitado",
// para que Administrador/Finanzas también vea el aviso "Excede cuota"
// en esta tabla. El campo ya venía en el modelo Transaccion — solo
// faltaba mostrarlo aquí.
//
// Cambio de esta entrega (7 dic 2026, Caso 4 punto 5): puedeReactivar()
// ya NO se basa en Estado = Descuento (ese icono directo se quita) sino
// en Estado = Reactivar — solo aparece cuando ya existe una solicitud del
// Aprobador Ejecutivo pendiente de respuesta. Nueva opción de filtro
// "Reactivar" en opcionesEstado.
//
// Corrección de esta entrega (22 dic 2026): el panel de detalle (offcanvas)
// mostraba "Comprobantes" siempre vacío, aunque el comprobante SÍ estuviera
// guardado en la base de datos. Causa idéntica a la que ya se había
// corregido en mi-transaccion.ts el 2 dic 2026, pero que nunca se replicó
// aquí: abrirDetalle() asignaba directamente la fila que viene de
// listarConFiltro() — y ese endpoint usa, del lado del backend,
// MapearAResponseSinComprobantes a propósito (para no cargar comprobantes
// de cada fila en un listado grande). Por diseño, solo GET
// /transacciones/{id} (obtenerPorId) trae el arreglo de comprobantes
// completo. Fix: abrirDetalle() ahora llama a obtenerPorId(transaccion.id)
// para obtener la versión completa antes de mostrarla en el panel —
// exactamente el mismo patrón que mi-transaccion.ts (refrescarSeleccionada).
// El refresco dentro de cargarTransacciones() también se corrigió: en vez
// de tomar la fila ya sin comprobantes del nuevo listado, vuelve a pedir
// obtenerPorId() para esa misma transacción seleccionada.

import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CurrencyPipe, DatePipe, NgClass } from '@angular/common';
import { FormBuilder, FormControl, ReactiveFormsModule } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatAutocompleteModule } from '@angular/material/autocomplete';
import { MatSelectModule } from '@angular/material/select';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { TransaccionesService } from '../../../core/services/transacciones';
import {
  Transaccion, TransaccionHistorial, EstadoTransaccion, ESTADO_TRANSACCION_A_NUMERO,
  NUMERO_A_ESTADO_TRANSACCION, ListarTransaccionesFiltro, OpcionesFiltroTransacciones
} from '../../../core/models/transaccion.models';
import { TransaccionDepositarDialog, TransaccionDepositarDialogData } from '../../../shared/transaccion-depositar-dialog/transaccion-depositar-dialog';
import { TransaccionReactivarDialog, TransaccionReactivarDialogData } from '../../../shared/transaccion-reactivar-dialog/transaccion-reactivar-dialog';
import { DateRangePicker } from '../../../shared/date-range-picker/date-range-picker';
import { TransaccionDetalle } from '../../../shared/transaccion-detalle/transaccion-detalle';

interface OpcionEstado {
  valor: EstadoTransaccion;
  etiqueta: string;
}

@Component({
  selector: 'app-transacciones-admin',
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
    MatAutocompleteModule,
    MatSelectModule,
    MatSidenavModule,
    MatDialogModule,
    DateRangePicker,
    TransaccionDetalle
  ],
  templateUrl: './transacciones-admin.html',
  styleUrl: './transacciones-admin.scss'
})
export class TransaccionesAdmin implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly transaccionesService = inject(TransaccionesService);
  private readonly dialog = inject(MatDialog);

  protected readonly columnas = [
    'id', 'usuario', 'tipoTransaccion', 'estado', 'montoSolicitado',
    'excedePresupuesto', 'montoDepositado', 'fechaCreacion', 'fechaDeposito', 'fechaAprobacion', 'acciones'
  ];

  protected readonly transacciones = signal<Transaccion[]>([]);

  // Opciones en cascada (estilo Excel/Power BI) de los 3 dropdowns de
  // filtro (Estatus/Usuario/Marca): cada lista llega ya acotada por los
  // OTROS filtros activos, nunca autorrestringida por su propio valor
  // seleccionado (18 dic 2026). Reemplaza los catálogos estáticos que
  // antes venían de UsuariosService/CatalogosService.
  protected readonly opcionesFiltro = signal<OpcionesFiltroTransacciones>({
    estados: [], usuarios: [], marcas: []
  });

  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly orden = signal<Sort>({ active: 'fechaCreacion', direction: 'desc' });

  protected readonly paginaActual = signal(0);
  protected readonly tamanoPagina = 14;

  protected readonly opcionesEstado: OpcionEstado[] = [
    { valor: 'Solicitada', etiqueta: 'Solicitada' },
    { valor: 'Aprobada', etiqueta: 'Aprobada' },
    { valor: 'Depositada', etiqueta: 'Depositada' },
    { valor: 'Comprobada', etiqueta: 'Comprobada' },
    { valor: 'Cerrada', etiqueta: 'Cerrada' },
    { valor: 'Rechazada', etiqueta: 'Rechazada' },
    { valor: 'PendienteCatalogoSat', etiqueta: 'Pendiente catálogo SAT' },
    { valor: 'SaldoPendiente', etiqueta: 'Saldo pendiente' },
    // Corrección (8 dic 2026): antes "Descuento de nómina" — se homologa a
    // "Descuento" en las 4 vistas que lo mostraban distinto.
    { valor: 'Descuento', etiqueta: 'Descuento' },
    // Corrección (9 dic 2026): antes "Cancelada" — se homologa a
    // "Eliminada" en las 4 vistas (ya era así en mi-transaccion y en el
    // componente compartido transaccion-detalle; solo faltaba aquí y en
    // transacciones-aprobador). El estado interno sigue siendo
    // EstadoTransaccion.Cancelada — es solo la etiqueta de texto.
    { valor: 'Cancelada', etiqueta: 'Eliminada' },
    // Caso 4, punto 5 (7 dic 2026).
    { valor: 'Reactivar', etiqueta: 'Reactivación solicitada' }
  ];

  // Dropdown de Estatus en cascada (18 dic 2026): toma solo los valores
  // numéricos que el backend reporta como realmente existentes en la BD
  // (dado el resto de filtros activos) y los traduce a su etiqueta usando
  // el diccionario fijo de arriba — así el texto sigue homologado
  // (Eliminada/Descuento/etc.) y nunca se muestra un estatus que no tenga
  // ninguna transacción registrada.
  protected readonly opcionesEstadoDisponibles = computed(() => {
    return this.opcionesFiltro().estados
      .map((o) => NUMERO_A_ESTADO_TRANSACCION[o.valor])
      .filter((valor): valor is EstadoTransaccion => !!valor)
      .map((valor) => ({
        valor,
        etiqueta: this.opcionesEstado.find((oe) => oe.valor === valor)?.etiqueta ?? valor
      }));
  });

  protected readonly formulario = this.fb.nonNullable.group({
    estado: this.fb.control<EstadoTransaccion | null>(null),
    usuarioId: this.fb.control<number | null>(null),
    marcaId: this.fb.control<number | null>(null)
  });

  // Rangos de fecha: ahora viven fuera del FormGroup porque los controla
  // el nuevo app-date-range-picker vía [(desde)]/[(hasta)] (no son
  // FormControl, son propiedades simples con two-way binding).
  protected fechaCreacionDesde: Date | null = null;
  protected fechaCreacionHasta: Date | null = null;
  protected fechaDepositoDesde: Date | null = null;
  protected fechaDepositoHasta: Date | null = null;

  // Los 4 campos de arriba NO son señales (son propiedades planas que usa
  // el two-way binding [(desde)]/[(hasta)] de app-date-range-picker), así
  // que un computed() que las lea directo nunca se vuelve a evaluar solo
  // porque cambien. Esta señal se incrementa a mano cada vez que cambia
  // cualquiera de los 2 rangos (ver onRangoCreacionCompleto/
  // onRangoDepositoCompleto/limpiarFiltros) para forzar que
  // hayFiltrosActivos() se vuelva a calcular.
  private readonly rangosVersion = signal(0);

  // Buscador de texto libre (folio o usuario), mismo patrón que
  // usuarios/listado.ts: FormControl + mat-autocomplete, filtrado
  // client-side sobre lo que ya está cargado.
  protected readonly busquedaControl = new FormControl('', { nonNullable: true });
  protected readonly busqueda = toSignal(this.busquedaControl.valueChanges, { initialValue: '' });

  // Corrección (17 dic 2026): al elegir una sugerencia del autocomplete,
  // antes el <mat-option [value]> dejaba el NOMBRE del usuario como texto
  // del input, y como la búsqueda es por texto libre, eso traía TODOS los
  // registros de ese usuario en vez de solo el folio elegido. Ahora la
  // selección fija este folio exacto; mientras folioSeleccionado() no sea
  // null, la tabla filtra únicamente por ese id, sin importar qué más diga
  // el texto visible del input. Se limpia en cuanto el usuario vuelve a
  // escribir a mano (ver (input) en el template) o al limpiar filtros.
  protected readonly folioSeleccionado = signal<number | null>(null);

  protected readonly sugerencias = computed(() => {
    const texto = this.busqueda().trim().toLowerCase();
    if (!texto) {
      return [];
    }
    return this.transacciones()
      .filter((t) =>
        String(t.id).includes(texto) ||
        t.usuario.toLowerCase().includes(texto)
      )
      .slice(0, 8);
  });

  protected seleccionarSugerencia(sugerencia: Transaccion): void {
    this.folioSeleccionado.set(sugerencia.id);
    // setValue con emitEvent:false para no disparar un valueChanges que
    // vuelva a abrir/recalcular sugerencias con el folio como texto.
    this.busquedaControl.setValue(`${sugerencia.id} · ${sugerencia.usuario}`, { emitEvent: false });
    this.paginaActual.set(0);
  }

  protected onBusquedaEscrita(): void {
    // El usuario volvió a teclear: la selección exacta de folio ya no
    // aplica, regresa a búsqueda libre por texto.
    if (this.folioSeleccionado() !== null) {
      this.folioSeleccionado.set(null);
    }
  }

  // Señal reactiva a los cambios del formulario (estado/usuario/marca) +
  // los rangos de fecha + la búsqueda, para habilitar/deshabilitar el
  // botón "Limpiar filtros" sin tener que leerlos todos en el template.
  protected readonly valoresFormulario = toSignal(this.formulario.valueChanges, {
    initialValue: this.formulario.getRawValue()
  });

  protected readonly hayFiltrosActivos = computed(() => {
    const v = this.valoresFormulario();
    this.rangosVersion(); // se lee solo para que este computed reaccione al cambiar los rangos
    return !!(v.estado || v.usuarioId || v.marcaId
      || this.fechaCreacionDesde || this.fechaCreacionHasta
      || this.fechaDepositoDesde || this.fechaDepositoHasta
      || this.busqueda().trim());
  });

  private readonly transaccionesFiltradasPorTexto = computed(() => {
    // Folio exacto elegido del autocomplete: deja solo ese registro,
    // ignorando el texto visible en el input (que incluye el nombre del
    // usuario solo para mostrarlo, no para filtrar por él).
    const folio = this.folioSeleccionado();
    if (folio !== null) {
      return this.transacciones().filter((t) => t.id === folio);
    }

    const texto = this.busqueda().trim().toLowerCase();
    if (!texto) {
      return this.transacciones();
    }
    return this.transacciones().filter((t) =>
      String(t.id).includes(texto) ||
      t.usuario.toLowerCase().includes(texto)
    );
  });

  protected readonly transaccionesOrdenadas = computed(() => {
    const { active, direction } = this.orden();
    const lista = [...this.transaccionesFiltradasPorTexto()];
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

  // ===== Offcanvas de detalle (solo lectura) =====
  // mode="side" (no "over"): el panel comparte el espacio con la tabla en
  // vez de taparla con un backdrop — la tabla sigue viva/manipulable con
  // el panel abierto (mismo comportamiento que Mendel y que mi-transaccion).
  protected readonly offcanvasAbierto = signal(false);
  protected readonly panelExpandido = signal(false);
  protected readonly transaccionSeleccionada = signal<Transaccion | null>(null);
  protected readonly historialSeleccionado = signal<TransaccionHistorial[]>([]);
  protected readonly cargandoHistorial = signal(false);

  ngOnInit(): void {
    this.cargarTransacciones();
    this.cargarOpcionesFiltro();
    this.busquedaControl.valueChanges.subscribe(() => this.paginaActual.set(0));
  }

  // Arma el filtro actual (mismo shape que usa cargarTransacciones) para
  // pasárselo tanto a listarConFiltro como a obtenerOpcionesFiltro — así
  // las opciones en cascada de los dropdowns siempre corresponden
  // exactamente a lo que la tabla puede llegar a mostrar.
  private construirFiltroActual(): ListarTransaccionesFiltro {
    const v = this.formulario.getRawValue();
    return {
      estado: v.estado ? ESTADO_TRANSACCION_A_NUMERO[v.estado] : undefined,
      usuarioId: v.usuarioId ?? undefined,
      marcaId: v.marcaId ?? undefined,
      fechaCreacionDesde: this.fechaCreacionDesde ? this.fechaCreacionDesde.toISOString() : undefined,
      fechaCreacionHasta: this.fechaCreacionHasta ? this.fechaCreacionHasta.toISOString() : undefined,
      fechaDepositoDesde: this.fechaDepositoDesde ? this.fechaDepositoDesde.toISOString() : undefined,
      fechaDepositoHasta: this.fechaDepositoHasta ? this.fechaDepositoHasta.toISOString() : undefined
    };
  }

  // Recalcula las 3 listas de opciones (Estatus/Usuario/Marca) en cascada:
  // se llama junto con cargarTransacciones() cada vez que cambia CUALQUIER
  // filtro (los 3 selects, los 2 rangos de fecha), para que cada dropdown
  // refleje los otros filtros activos sin autorrestringirse por su propio
  // valor ya elegido (18 dic 2026).
  protected cargarOpcionesFiltro(): void {
    const filtro = this.construirFiltroActual();
    this.transaccionesService.obtenerOpcionesFiltro(filtro).subscribe({
      next: (opciones) => this.opcionesFiltro.set(opciones),
      error: () => { /* los dropdowns simplemente quedan como estaban */ }
    });
  }

  protected cargarTransacciones(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);

    const filtro = this.construirFiltroActual();

    this.transaccionesService.listarConFiltro(filtro).subscribe({
      next: (transacciones) => {
        this.transacciones.set(transacciones);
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
        this.errorMensaje.set('No se pudo cargar el listado de transacciones.');
        this.cargando.set(false);
      }
    });
  }

  // Trae la versión completa (con comprobantes) de una transacción y la
  // deja como seleccionada en el panel. Usado tanto al abrir el detalle
  // como al refrescarlo tras recargar el listado — mismo patrón que
  // mi-transaccion.ts (corrección 22 dic 2026, antes solo existía ahí).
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
    // Se asigna de inmediato la fila de la tabla para que el panel abra
    // sin esperar al segundo round-trip (así se ven montos/estado al
    // instante), y refrescarSeleccionada() la reemplaza enseguida con la
    // versión completa que sí trae comprobantes — corrección 22 dic 2026,
    // mismo patrón que mi-transaccion.ts (abrirDetalle/refrescarSeleccionada).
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

  // Llamado por app-date-range-picker al dar click en "Aplicar" (su
  // rangoCompleto ya trae el inicio del día / fin del día listos).
  protected onRangoCreacionCompleto(rango: { desde: Date | null; hasta: Date | null }): void {
    this.fechaCreacionDesde = rango.desde;
    this.fechaCreacionHasta = rango.hasta;
    this.rangosVersion.update((v) => v + 1);
    this.cargarTransacciones();
    this.cargarOpcionesFiltro();
  }

  protected onRangoDepositoCompleto(rango: { desde: Date | null; hasta: Date | null }): void {
    this.fechaDepositoDesde = rango.desde;
    this.fechaDepositoHasta = rango.hasta;
    this.rangosVersion.update((v) => v + 1);
    this.cargarTransacciones();
    this.cargarOpcionesFiltro();
  }

  protected limpiarFiltros(): void {
    this.formulario.reset();
    this.fechaCreacionDesde = null;
    this.fechaCreacionHasta = null;
    this.fechaDepositoDesde = null;
    this.fechaDepositoHasta = null;
    this.rangosVersion.update((v) => v + 1);
    this.folioSeleccionado.set(null);
    this.busquedaControl.setValue('');
    this.cargarTransacciones();
    this.cargarOpcionesFiltro();
  }

  protected ordenarPor(sort: Sort): void {
    this.orden.set(sort);
    this.paginaActual.set(0);
  }

  protected cambiarPagina(evento: PageEvent): void {
    this.paginaActual.set(evento.pageIndex);
  }

  protected puedeDepositar(transaccion: Transaccion): boolean {
    return transaccion.estado === 'Aprobada';
  }

  // Corrección Caso 4, punto 5 (7 dic 2026): el icono directo de reactivar
  // ya NO aparece en Descuento (eso ahora lo dispara el Aprobador
  // Ejecutivo desde transacciones-aprobador, con motivo obligatorio).
  // Administrador/Finanzas solo actúan cuando ya existe una solicitud
  // pendiente, es decir cuando la transacción está en Estado = Reactivar.
  protected puedeReactivar(transaccion: Transaccion): boolean {
    return transaccion.estado === 'Reactivar';
  }

  protected depositar(transaccion: Transaccion): void {
    const dialogRef = this.dialog.open(TransaccionDepositarDialog, {
      width: '420px',
      maxWidth: '95vw',
      data: { transaccion } satisfies TransaccionDepositarDialogData
    });

    dialogRef.afterClosed().subscribe((depositada) => {
      if (depositada) {
        this.cargarTransacciones();
      }
    });
  }

  protected reactivar(transaccion: Transaccion): void {
    const dialogRef = this.dialog.open(TransaccionReactivarDialog, {
      width: '560px',
      maxWidth: '95vw',
      data: { transaccion } satisfies TransaccionReactivarDialogData
    });

    dialogRef.afterClosed().subscribe((reactivada) => {
      if (reactivada) {
        this.cargarTransacciones();
      }
    });
  }

  protected etiquetaEstado(estado: string): string {
    return this.opcionesEstado.find((o) => o.valor === estado)?.etiqueta ?? estado;
  }

  protected claseEstado(estado: string): string {
    return `estado-${estado.toLowerCase()}`;
  }

  // Mismo patrón que usuarios/listado.ts, para que el avatar de iniciales
  // en la columna Usuario se vea y comporte exactamente igual.
  protected obtenerIniciales(nombre: string): string {
    if (!nombre) return '';

    const limpio = nombre.trim();
    if (limpio.length === 0) return '';

    if (limpio.length >= 2) {
      const primera = limpio[0];
      const segunda = limpio[1];

      if (primera.toLowerCase() === segunda.toLowerCase()) {
        const tercera = limpio.length >= 3 ? limpio[2] : '';
        return (primera + tercera).toUpperCase();
      }

      return (primera + segunda).toUpperCase();
    }

    return limpio[0].toUpperCase();
  }
}
