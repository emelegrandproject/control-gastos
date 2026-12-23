// ============================================================
// NUEVO ARCHIVO: src/app/features/reportes/reportes.ts
// ============================================================
// Pantalla única "Reportes" con 3 pestañas (mat-tab-group):
//   1) Dashboard operativo por estatus (KPI + Sankey de 1 nivel en SVG
//      propio, reemplazó las gráficas de ngx-charts el 20 dic 2026; movido
//      a la primera posición el 21 dic 2026, a petición del usuario, con
//      una animación de "crecimiento progresivo" de las bandas al cargar)
//   2) Resumen por Centro de Costo/Marca (con filtros en cascada de
//      Estatus/Usuario, 20 dic 2026)
//   3) Resumen por Usuario
// Cada tab comparte los mismos filtros de arriba (Marca, Periodo) y tiene
// su propio botón de exportar a Excel. Sigue el mismo patrón visual de
// "campo-boton" + chips de estado que transacciones-admin, para que se
// vea homologado con el resto del sistema.

import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CurrencyPipe, DecimalPipe, NgClass } from '@angular/common';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatTabsModule } from '@angular/material/tabs';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { ReportesService } from '../../core/services/reportes';
import { CatalogosService } from '../../core/services/catalogos'; // ya existente: para el dropdown de Marca
import { AuthService } from '../../core/services/auth';
import { DateRangePicker } from '../../shared/date-range-picker/date-range-picker';
import {
  FiltroReporte, ResumenCentroCosto, ResumenUsuario,
  OpcionesFiltroReporte, SankeyEstatus, SankeyEstatusItem,
  NUMERO_A_ESTADO_REPORTE
} from '../../core/models/reporte.models';

interface OpcionMarcaDropdown {
  id: number;
  nombre: string;
}

// Rama del Sankey ya con las coordenadas/medidas resueltas para dibujar
// el SVG (ver sankeyRamas() más abajo).
interface RamaSankeyDibujable extends SankeyEstatusItem {
  etiqueta: string;
  color: string;
  y: number;
  alto: number;
  anchoBandaOrigen: number;
}

// Mismas 11 etiquetas homologadas ya usadas en transacciones-admin.ts, para
// que el dashboard muestre exactamente el mismo texto que el resto del
// sistema (p. ej. "Eliminada" en vez de "Cancelada").
const ETIQUETA_ESTADO: Record<string, string> = {
  Solicitada: 'Solicitada',
  Aprobada: 'Aprobada',
  Depositada: 'Depositada',
  Comprobada: 'Comprobada',
  Cerrada: 'Cerrada',
  Rechazada: 'Rechazada',
  PendienteCatalogoSat: 'Pendiente catálogo SAT',
  SaldoPendiente: 'Saldo pendiente',
  Descuento: 'Descuento',
  Cancelada: 'Eliminada',
  Reactivar: 'Reactivación solicitada'
};

// Mismos 11 pares de colores exactos de transacciones-admin.scss
// (.chip-estado), para que las barras/dona del dashboard usen la misma
// paleta que ya conoce el usuario en toda la aplicación.
const COLOR_ESTADO: Record<string, string> = {
  Solicitada: '#1565c0',
  Aprobada: '#2e7d32',
  Depositada: '#5e35b1',
  Comprobada: '#00695c',
  Cerrada: '#455a64',
  Rechazada: '#c62828',
  PendienteCatalogoSat: '#f9a825',
  SaldoPendiente: '#ef6c00',
  Descuento: '#ad1457',
  Cancelada: '#757575',
  Reactivar: '#e65100'
};

@Component({
  selector: 'app-reportes',
  imports: [
    CurrencyPipe,
    DecimalPipe,
    NgClass,
    ReactiveFormsModule,
    MatTabsModule,
    MatTableModule,
    MatSortModule,
    MatButtonModule,
    MatIconModule,
    MatTooltipModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    DateRangePicker
  ],
  templateUrl: './reportes.html',
  styleUrl: './reportes.scss'
})
export class Reportes implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly reportesService = inject(ReportesService);
  private readonly catalogosService = inject(CatalogosService);
  protected readonly authService = inject(AuthService);

  // ===== Filtros compartidos por las 3 pestañas =====

  protected readonly marcas = signal<OpcionMarcaDropdown[]>([]);

  // Opciones en cascada de los dropdowns de filtro (20 dic 2026). Mismo
  // comportamiento tipo Excel/Power BI que transacciones-admin: solo se
  // ofrecen valores que realmente existen en la BD dados los otros filtros
  // activos, con "Todos"/"Todas" siempre disponible (se maneja con
  // [value]="null" en el template).
  //
  // Mes/Año (20 dic 2026, revertido el mismo día): se quitaron de la UI —
  // el usuario señaló que el calendario de Rango libre ya cubre cualquier
  // periodo (incluido "todo el histórico" con un rango amplio), así que
  // tener Mes/Año como selects aparte era redundante y generaba casos
  // ambiguos ("Todos" en ambos a la vez). El backend conserva esos 2
  // campos en FiltroReporte/opciones-filtro por compatibilidad, pero ya no
  // se llenan desde aquí salvo por mesActual/anioActual (ver abajo), que
  // son fijos y no editables por el usuario.
  protected readonly opcionesFiltro = signal<OpcionesFiltroReporte>({
    estados: [], usuarios: [], marcas: [], meses: [], anios: []
  });

  protected etiquetaEstadoOpcion(valor: number): string {
    return this.etiquetaEstado(valor);
  }

  private cargarOpcionesFiltro(): void {
    this.reportesService.obtenerOpcionesFiltro(this.construirFiltroActual()).subscribe({
      next: (opciones) => this.opcionesFiltro.set(opciones),
      error: () => this.opcionesFiltro.set({ estados: [], usuarios: [], marcas: [], meses: [], anios: [] })
    });
  }

  // Rango libre: el único filtro de fecha visible ahora (20 dic 2026). Si
  // no se ha elegido un rango, se manda el mes/año ACTUAL (fijo, no
  // editable) como default — mismo comportamiento de siempre al abrir la
  // pantalla, solo que ya no hay selects de Mes/Año en pantalla para ello.
  protected rangoDesde: Date | null = null;
  protected rangoHasta: Date | null = null;
  private readonly rangoVersion = signal(0);
  private readonly mesActual = new Date().getMonth() + 1;
  private readonly anioActual = new Date().getFullYear();

  protected readonly formulario = this.fb.nonNullable.group({
    marcaId: this.fb.control<number | null>(null),
    estado: this.fb.control<number | null>(null),
    usuarioId: this.fb.control<number | null>(null)
  });

  private readonly valoresFormulario = toSignal(this.formulario.valueChanges, {
    initialValue: this.formulario.getRawValue()
  });

  protected readonly hayRangoLibre = computed(() => {
    this.rangoVersion();
    return !!(this.rangoDesde && this.rangoHasta);
  });

  private construirFiltroActual(): FiltroReporte {
    const v = this.formulario.getRawValue();
    const base = this.rangoDesde && this.rangoHasta
      ? {
          marcaId: v.marcaId ?? undefined,
          fechaDesde: this.rangoDesde.toISOString(),
          fechaHasta: this.rangoHasta.toISOString()
        }
      : {
          marcaId: v.marcaId ?? undefined,
          mes: this.mesActual,
          anio: this.anioActual
        };
    return {
      ...base,
      estado: v.estado ?? undefined,
      usuarioId: v.usuarioId ?? undefined
    };
  }

  protected onRangoLibreCompleto(rango: { desde: Date | null; hasta: Date | null }): void {
    this.rangoDesde = rango.desde;
    this.rangoHasta = rango.hasta;
    this.rangoVersion.update((v) => v + 1);
    this.cargarOpcionesFiltro();
    this.cargarTodo();
  }

  protected limpiarRangoLibre(): void {
    this.rangoDesde = null;
    this.rangoHasta = null;
    this.rangoVersion.update((v) => v + 1);
    this.cargarOpcionesFiltro();
    this.cargarTodo();
  }

  // ===== Tab 1: Resumen por Centro de Costo/Marca =====

  protected readonly cargandoCentros = signal(true);
  protected readonly errorCentros = signal<string | null>(null);
  protected readonly centrosCosto = signal<ResumenCentroCosto[]>([]);
  protected readonly ordenCentros = signal<Sort>({ active: 'centroCosto', direction: 'asc' });
  protected readonly columnasCentros = ['centroCosto', 'marca', 'presupuestoTotal', 'gastado', 'saldo', 'porcentajeUsado'];

  protected readonly centrosCostoOrdenados = computed(() => {
    const { active, direction } = this.ordenCentros();
    const lista = [...this.centrosCosto()];
    if (!active || !direction) return lista;
    const factor = direction === 'asc' ? 1 : -1;
    return lista.sort((a, b) => {
      const va = a[active as keyof ResumenCentroCosto];
      const vb = b[active as keyof ResumenCentroCosto];
      if (typeof va === 'number' && typeof vb === 'number') return (va - vb) * factor;
      return String(va).localeCompare(String(vb)) * factor;
    });
  });

  protected ordenarCentros(sort: Sort): void {
    this.ordenCentros.set(sort);
  }

  // ===== Tab 2: Resumen por Usuario =====

  protected readonly cargandoUsuarios = signal(true);
  protected readonly errorUsuarios = signal<string | null>(null);
  protected readonly resumenUsuarios = signal<ResumenUsuario[]>([]);
  protected readonly ordenUsuarios = signal<Sort>({ active: 'usuario', direction: 'asc' });
  protected readonly columnasUsuarios = ['usuario', 'marca', 'cuotaIndividual', 'gastado', 'saldo'];

  protected readonly resumenUsuariosOrdenado = computed(() => {
    const { active, direction } = this.ordenUsuarios();
    const lista = [...this.resumenUsuarios()];
    if (!active || !direction) return lista;
    const factor = direction === 'asc' ? 1 : -1;
    return lista.sort((a, b) => {
      const va = a[active as keyof ResumenUsuario];
      const vb = b[active as keyof ResumenUsuario];
      if (typeof va === 'number' && typeof vb === 'number') return (va - vb) * factor;
      return String(va).localeCompare(String(vb)) * factor;
    });
  });

  protected ordenarUsuarios(sort: Sort): void {
    this.ordenUsuarios.set(sort);
  }

  // ===== Tab 3: Dashboard operativo por estatus (Sankey de 1 nivel) =====
  //
  // 20 dic 2026: se reemplazaron las gráficas de barras/dona de ngx-charts
  // por un Sankey dibujado a mano en SVG (sin librería — ver
  // artifact-diagramming): 1 nodo origen "Total de transacciones" a la
  // izquierda, 11 ramas de Estatus a la derecha, grosor de banda
  // proporcional al monto (no a la cantidad), con click para resaltar una
  // rama y ver su detalle en la tarjeta de la derecha.

  protected readonly cargandoDashboard = signal(true);
  protected readonly errorDashboard = signal<string | null>(null);
  protected readonly sankey = signal<SankeyEstatus>({ ramas: [], montoTotal: 0, totalTransacciones: 0 });
  protected readonly ramaSeleccionada = signal<number | null>(null);

  // Medidas del lienzo del Sankey. viewBox fijo, escala por CSS
  // (max-width:100%; height:auto) — ver reportes.scss.
  //
  // 20 dic 2026: se corrigió el recorte de texto reportado por el usuario
  // (etiquetas como "Re"/"M)" cortadas a la derecha) — la tarjeta ahora usa
  // el ancho COMPLETO del tab (el detalle de la rama se movió abajo, ya no
  // comparte fila), y se amplió sankeyAncho + el margen derecho dedicado a
  // texto (antes el nodo/etiqueta vivían casi pegados al borde del viewBox).
  private readonly sankeyAncho = 920;
  private readonly sankeyAlto = 420;
  private readonly sankeyMargenEtiquetaDerecha = 230;
  private readonly sankeyPaddingY = 12;
  private readonly sankeyAltoNodoOrigen = 40;
  private readonly sankeyGapRamas = 6;
  private readonly sankeyAnchoNodo = 18;

  protected readonly sankeyOrigenY = computed(() => this.sankeyAlto / 2 - this.sankeyAltoNodoOrigen / 2);

  // Coordenadas x reutilizadas por el template (nodo derecho y sus 2
  // líneas de texto), para no repetir el cálculo del margen en el HTML.
  protected readonly sankeyXNodoDerecho = computed(() => this.sankeyAncho - this.sankeyMargenEtiquetaDerecha);
  protected readonly sankeyXEtiquetaDerecha = computed(() => this.sankeyXNodoDerecho() + this.sankeyAnchoNodo + 6);

  // Calcula la posición vertical (y, alto) de cada rama, proporcional a su
  // monto, apiladas de arriba a abajo con un pequeño espacio entre ellas —
  // mismo criterio visual que el Sankey de Mendel que se tomó de
  // referencia (banda = proporción del total).
  protected readonly ramasSankey = computed((): RamaSankeyDibujable[] => {
    const datos = this.sankey();
    const ramasConMonto = datos.ramas.filter((r) => r.montoSolicitado > 0);
    if (ramasConMonto.length === 0 || datos.montoTotal <= 0) return [];

    const altoDisponible = this.sankeyAlto - this.sankeyPaddingY * 2 - this.sankeyGapRamas * (ramasConMonto.length - 1);
    let y = this.sankeyPaddingY;

    return ramasConMonto.map((rama) => {
      const alto = Math.max(6, (rama.montoSolicitado / datos.montoTotal) * altoDisponible);
      const dibujable: RamaSankeyDibujable = {
        ...rama,
        etiqueta: this.etiquetaEstado(rama.estado),
        color: this.colorEstado(rama.estado),
        y,
        alto,
        anchoBandaOrigen: alto
      };
      y += alto + this.sankeyGapRamas;
      return dibujable;
    });
  });

  // Path SVG de la banda curva (curva de Bézier tipo "S", igual técnica que
  // usan los Sankey de d3-sankey) que conecta el nodo origen con cada rama.
  protected bandaSankeyPath(rama: RamaSankeyDibujable): string {
    const xOrigen = this.sankeyAnchoNodo;
    const xDestino = this.sankeyXNodoDerecho();
    const yOrigenTop = this.sankeyOrigenY();
    const yOrigenBottom = yOrigenTop + this.sankeyAltoNodoOrigen;
    // Reparte verticalmente, dentro del nodo origen, la franja que le
    // corresponde a esta rama (mismo orden/proporción que su propio alto).
    const ramas = this.ramasSankey();
    const indice = ramas.findIndex((r) => r.estado === rama.estado);
    const alturaTotalRamas = ramas.reduce((suma, r) => suma + r.alto, 0) || 1;
    const escala = this.sankeyAltoNodoOrigen / alturaTotalRamas;
    const origenTop = yOrigenTop + ramas.slice(0, indice).reduce((s, r) => s + r.alto * escala, 0);
    const origenBottom = origenTop + rama.alto * escala;

    const destinoTop = rama.y;
    const destinoBottom = rama.y + rama.alto;
    const xMedio = (xOrigen + xDestino) / 2;

    return [
      `M ${xOrigen},${origenTop}`,
      `C ${xMedio},${origenTop} ${xMedio},${destinoTop} ${xDestino},${destinoTop}`,
      `L ${xDestino},${destinoBottom}`,
      `C ${xMedio},${destinoBottom} ${xMedio},${origenBottom} ${xOrigen},${origenBottom}`,
      'Z'
    ].join(' ');
  }

  protected seleccionarRama(estado: number): void {
    this.ramaSeleccionada.update((actual) => (actual === estado ? null : estado));
  }

  protected readonly ramaSeleccionadaDetalle = computed(() => {
    const seleccion = this.ramaSeleccionada();
    if (seleccion === null) return null;
    return this.ramasSankey().find((r) => r.estado === seleccion) ?? null;
  });

  protected etiquetaEstado(numero: number): string {
    const clave = NUMERO_A_ESTADO_REPORTE[numero];
    return clave ? (ETIQUETA_ESTADO[clave] ?? clave) : `Estado ${numero}`;
  }

  private colorEstado(numero: number): string {
    const clave = NUMERO_A_ESTADO_REPORTE[numero];
    return clave ? (COLOR_ESTADO[clave] ?? '#9e9e9e') : '#9e9e9e';
  }

  // claseEstado() replica el mismo sufijo usado en .chip-estado de
  // transacciones-admin.scss, para las tarjetas KPI de la tab 3.
  protected claseEstadoPorNumero(numero: number): string {
    const clave = NUMERO_A_ESTADO_REPORTE[numero] ?? '';
    return `estado-${clave.toLowerCase()}`;
  }

  // ===== Exportar (una por pestaña) =====

  protected readonly exportandoCentros = signal(false);
  protected readonly exportandoUsuarios = signal(false);

  protected exportarCentrosCosto(): void {
    this.exportandoCentros.set(true);
    this.reportesService.exportarResumenCentrosCosto(this.construirFiltroActual()).subscribe({
      next: (blob) => { this.descargarArchivo(blob, 'resumen-centros-costo.xlsx'); this.exportandoCentros.set(false); },
      error: () => this.exportandoCentros.set(false)
    });
  }

  protected exportarUsuarios(): void {
    this.exportandoUsuarios.set(true);
    this.reportesService.exportarResumenUsuarios(this.construirFiltroActual()).subscribe({
      next: (blob) => { this.descargarArchivo(blob, 'resumen-usuarios.xlsx'); this.exportandoUsuarios.set(false); },
      error: () => this.exportandoUsuarios.set(false)
    });
  }

  private descargarArchivo(blob: Blob, nombre: string): void {
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = nombre;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
  }

  // ===== Carga inicial y recarga ante cambio de filtros =====

  ngOnInit(): void {
    this.catalogosService.listarMarcas().subscribe({
      next: (marcas) => this.marcas.set(marcas.map((m) => ({ id: m.id, nombre: m.nombre }))),
      error: () => this.marcas.set([])
    });
    this.cargarOpcionesFiltro();
    this.cargarTodo();
  }

  protected onFiltroCambiado(): void {
    // Cualquier cambio de filtro puede afectar las opciones en cascada de
    // Centros de Costo (Marca/Mes/Año también entran en ConstruirQueryFiltrado
    // del backend), así que se recargan junto con los 3 reportes.
    this.cargarOpcionesFiltro();
    this.cargarTodo();
  }

  private cargarTodo(): void {
    const filtro = this.construirFiltroActual();

    this.cargandoCentros.set(true);
    this.errorCentros.set(null);
    this.reportesService.obtenerResumenCentrosCosto(filtro).subscribe({
      next: (datos) => { this.centrosCosto.set(datos); this.cargandoCentros.set(false); },
      error: () => { this.errorCentros.set('No se pudo cargar el resumen por Centro de Costo.'); this.cargandoCentros.set(false); }
    });

    this.cargandoUsuarios.set(true);
    this.errorUsuarios.set(null);
    this.reportesService.obtenerResumenUsuarios(filtro).subscribe({
      next: (datos) => { this.resumenUsuarios.set(datos); this.cargandoUsuarios.set(false); },
      error: () => { this.errorUsuarios.set('No se pudo cargar el resumen por Usuario.'); this.cargandoUsuarios.set(false); }
    });

    this.cargandoDashboard.set(true);
    this.errorDashboard.set(null);
    this.ramaSeleccionada.set(null);
    this.reportesService.obtenerSankeyEstatus(filtro).subscribe({
      next: (datos) => { this.sankey.set(datos); this.cargandoDashboard.set(false); },
      error: () => { this.errorDashboard.set('No se pudo cargar el dashboard.'); this.cargandoDashboard.set(false); }
    });
  }
}
