// ============================================================
// REEMPLAZA: src/app/shared/date-range-picker/date-range-picker.ts
// ============================================================
//
// Cambios de esta entrega (16 dic 2026, versión definitiva), sobre la
// versión anterior:
//
// FIX REAL del bug de sincronización (las dos entregas anteriores de
// hoy NO lo resolvían; esta sí, verificada reproduciendo el bug en un
// proyecto Angular real con exactamente @angular/material 22.2.4 antes
// de entregarla):
//
// La causa raíz era otra por completo: en Angular Material 22,
// `(viewChanged)` de MatCalendar YA NO se emite al navegar de mes con
// las flechas ‹ › del header (se confirmó leyendo el código fuente de
// @angular/material: el setter de `currentView` es el ÚNICO lugar que
// emite viewChanged, y las flechas solo cambian `activeDate`, nunca
// `currentView` — currentView solo cambia entre vista "month" / "year"
// / "multi-year", por ejemplo al hacer clic en el label "DIC 2026").
// Por eso `onMesIzqChange`/`onMesDerChange` NUNCA se ejecutaban al
// navegar con las flechas — se confirmó con console.log: el método
// jamás se invocaba. Las dos entregas anteriores de hoy intentaban
// arreglar CÓMO se repinta el calendario espejo (binding, luego
// ApplicationRef.tick()), pero el verdadero problema era que el propio
// disparador de la sincronización nunca llegaba a dispararse.
//
// Solución: en vez de (viewChanged), ahora se usa `stateChanges` — un
// Subject<void> público de MatCalendar que SÍ emite en cada cambio real
// de `activeDate` (confirmado en el código fuente: el setter de
// activeDate llama a `this.stateChanges.next()`), además de en cambios
// de currentView/minDate/maxDate. Cada calendario se suscribe al
// stateChanges del OTRO en abrirPanel() (una vez que ambos ViewChild ya
// existen), y en cada emisión compara el mes/año actual del calendario
// contra el último que se conocía: si cambió, se considera que el
// usuario navegó ese calendario y se sincroniza el otro en espejo. Así
// se detecta la navegación sin depender de un evento que, en esta
// versión de Material, no se dispara para este caso.
//
// Se conserva la asignación directa a `calendarioDer.activeDate` (sigue
// siendo la única forma soportada de moverlo por código) seguida de
// `ApplicationRef.tick()` para forzar el repintado inmediato del hijo
// (su propio set activeDate solo hace markForCheck(), no repinta solo).
//
// No se tocó nada de diseño/CSS. El HTML sí cambia: se quitan los
// bindings (viewChanged) de ambos <mat-calendar> (ya no se usan).
//
// Cambios de la entrega anterior (23 nov 2026), que se conservan:
//
// El repintado "en vivo" (hover de atajo, hover de día, botón "Todo")
// no depende de reasignar [dateClass] y esperar a que Angular vuelva a
// correr change detection sobre mat-calendar. En vez de eso, el
// hover/preview en vivo pinta directo el DOM ya renderizado de cada
// calendario (agrega/quita clases CSS en las celdas
// .mat-calendar-body-cell), sin esperar a Angular. Esto es instantáneo
// y no depende de ningún ciclo de change detection.

import {
  Component, EventEmitter, Input, Output, ViewChild, ElementRef,
  TemplateRef, ViewContainerRef, OnDestroy, signal, ApplicationRef
} from '@angular/core';
import { Subscription } from 'rxjs';
import { Overlay, OverlayRef, ConnectedPosition } from '@angular/cdk/overlay';
import { TemplatePortal } from '@angular/cdk/portal';
import { MatCalendar, MatDatepickerModule } from '@angular/material/datepicker';
import { MatNativeDateModule, DateAdapter } from '@angular/material/core';
import { MatIconModule } from '@angular/material/icon';

interface Atajo {
  etiqueta: string;
  calcular: () => { desde: Date; hasta: Date };
}

function inicioDelDia(d: Date): Date {
  const copia = new Date(d);
  copia.setHours(0, 0, 0, 0);
  return copia;
}

function finDelDia(d: Date): Date {
  const copia = new Date(d);
  copia.setHours(23, 59, 59, 999);
  return copia;
}

const CLASES_RANGO = ['rango-dia', 'rango-inicio', 'rango-fin', 'rango-medio', 'rango-unico'];

@Component({
  selector: 'app-date-range-picker',
  standalone: true,
  imports: [MatDatepickerModule, MatNativeDateModule, MatIconModule],
  templateUrl: './date-range-picker.html',
  styleUrl: './date-range-picker.scss'
})
export class DateRangePicker implements OnDestroy {
  @Input() etiqueta = 'Rango de fechas';
  @Input() desde: Date | null = null;
  @Input() hasta: Date | null = null;
  @Output() desdeChange = new EventEmitter<Date | null>();
  @Output() hastaChange = new EventEmitter<Date | null>();
  @Output() rangoCompleto = new EventEmitter<{ desde: Date | null; hasta: Date | null }>();

  @ViewChild('campoBoton', { static: true }) campoBoton!: ElementRef<HTMLElement>;
  @ViewChild('panelTemplate', { static: true }) panelTemplate!: TemplateRef<unknown>;
  @ViewChild('calendarioIzq') calendarioIzq?: MatCalendar<Date>;
  @ViewChild('calendarioDer') calendarioDer?: MatCalendar<Date>;
  @ViewChild('calIzqWrap', { read: ElementRef }) calIzqWrap?: ElementRef<HTMLElement>;
  @ViewChild('calDerWrap', { read: ElementRef }) calDerWrap?: ElementRef<HTMLElement>;

  protected readonly abierto = signal(false);
  protected readonly mesIzquierdo = signal<Date>(new Date());
  protected readonly mesDerecho = signal<Date>(this.sumarMes(new Date(), 1));

  protected readonly seleccionDesde = signal<Date | null>(null);
  protected readonly seleccionHasta = signal<Date | null>(null);
  protected readonly eligiendoFin = signal(false);

  protected readonly atajos: Atajo[] = [
    { etiqueta: 'Hoy', calcular: () => { const h = new Date(); return { desde: h, hasta: h }; } },
    { etiqueta: 'Últimos 14 días', calcular: () => this.ultimosDias(14) },
    { etiqueta: 'Últimos 30 días', calcular: () => this.ultimosDias(30) },
    { etiqueta: 'Este mes', calcular: () => this.rangoMes(0) },
    { etiqueta: 'Mes anterior', calcular: () => this.rangoMes(-1) },
    { etiqueta: 'Últimos 3 meses', calcular: () => this.ultimosMeses(3) },
    { etiqueta: 'Últimos 6 meses', calcular: () => this.ultimosMeses(6) }
  ];

  private overlayRef: OverlayRef | null = null;
  private listenersCeldas: Array<() => void> = [];

  // Suscripciones a stateChanges de cada calendario (ver explicación de
  // esta entrega en el encabezado del archivo); se crean en abrirPanel()
  // y se destruyen en cerrarPanel()/ngOnDestroy.
  private subIzq?: Subscription;
  private subDer?: Subscription;
  private ultimoMesIzq: string | null = null;
  private ultimoMesDer: string | null = null;

  // Rango que se está previsualizando AHORA MISMO por hover (de un atajo
  // o de una celda); vive fuera de Angular a propósito, porque se pinta
  // directo en el DOM sin pasar por change detection.
  private previewDesde: Date | null = null;
  private previewHasta: Date | null = null;

  constructor(
    private readonly overlay: Overlay,
    private readonly viewContainerRef: ViewContainerRef,
    private readonly dateAdapter: DateAdapter<Date>,
    private readonly appRef: ApplicationRef
  ) {
    this.dateAdapter.setLocale('es-MX');
  }

  protected get textoCampo(): string {
    if (!this.desde && !this.hasta) {
      return '';
    }
    const fmt = (d: Date | null) => d ? this.formatearCorto(d) : '…';
    return `${fmt(this.desde)} → ${fmt(this.hasta)}`;
  }

  private formatearCorto(d: Date): string {
    const dia = String(d.getDate()).padStart(2, '0');
    const mes = String(d.getMonth() + 1).padStart(2, '0');
    return `${dia}/${mes}/${d.getFullYear()}`;
  }

  protected abrirPanel(): void {
    if (this.abierto()) {
      return;
    }

    this.seleccionDesde.set(this.desde);
    this.seleccionHasta.set(this.hasta);
    this.eligiendoFin.set(!!(this.desde && !this.hasta));
    this.previewDesde = null;
    this.previewHasta = null;

    const base = this.desde ?? new Date();
    this.mesIzquierdo.set(new Date(base.getFullYear(), base.getMonth(), 1));
    this.mesDerecho.set(this.sumarMes(this.mesIzquierdo(), 1));

    const posiciones: ConnectedPosition[] = [
      { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: 6 },
      { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -6 }
    ];

    const positionStrategy = this.overlay.position()
      .flexibleConnectedTo(this.campoBoton)
      .withPositions(posiciones)
      .withFlexibleDimensions(false)
      .withPush(true);

    this.overlayRef = this.overlay.create({
      positionStrategy,
      scrollStrategy: this.overlay.scrollStrategies.reposition(),
      hasBackdrop: true,
      backdropClass: 'cdk-overlay-transparent-backdrop'
    });

    this.overlayRef.backdropClick().subscribe(() => this.cerrarPanel());
    this.overlayRef.attach(new TemplatePortal(this.panelTemplate, this.viewContainerRef));
    this.abierto.set(true);

    this.ultimoMesIzq = this.claveMes(this.mesIzquierdo());
    this.ultimoMesDer = this.claveMes(this.mesDerecho());

    // Las celdas de mat-calendar (y los ViewChild #calendarioIzq /
    // #calendarioDer) se renderizan después de este ciclo; se engancha
    // la delegación de hover, el primer pintado, y la suscripción a
    // stateChanges de cada calendario en el siguiente tick, cuando el
    // DOM y los ViewChild ya existen.
    setTimeout(() => {
      this.engancharHoverCeldas();
      this.repintarDom();
      this.engancharSincronizacionMeses();
    }, 0);
  }

  // Ver explicación completa en el encabezado del archivo: (viewChanged)
  // de MatCalendar no se emite al navegar de mes con las flechas en esta
  // versión de Angular Material, así que se usa stateChanges (sí emite
  // en cada cambio real de activeDate) y se detecta manualmente si el
  // mes/año visible cambió respecto al último conocido.
  private engancharSincronizacionMeses(): void {
    this.subIzq?.unsubscribe();
    this.subDer?.unsubscribe();

    if (this.calendarioIzq) {
      this.subIzq = this.calendarioIzq.stateChanges.subscribe(() => {
        if (this.sincronizandoMeses || !this.calendarioIzq) {
          return;
        }
        const claveActual = this.claveMes(this.calendarioIzq.activeDate);
        if (claveActual === this.ultimoMesIzq) {
          return;
        }
        this.ultimoMesIzq = claveActual;
        this.onMesIzqCambio(this.calendarioIzq.activeDate);
      });
    }

    if (this.calendarioDer) {
      this.subDer = this.calendarioDer.stateChanges.subscribe(() => {
        if (this.sincronizandoMeses || !this.calendarioDer) {
          return;
        }
        const claveActual = this.claveMes(this.calendarioDer.activeDate);
        if (claveActual === this.ultimoMesDer) {
          return;
        }
        this.ultimoMesDer = claveActual;
        this.onMesDerCambio(this.calendarioDer.activeDate);
      });
    }
  }

  private desengancharSincronizacionMeses(): void {
    this.subIzq?.unsubscribe();
    this.subIzq = undefined;
    this.subDer?.unsubscribe();
    this.subDer = undefined;
  }

  private claveMes(fecha: Date): string {
    return `${fecha.getFullYear()}-${fecha.getMonth()}`;
  }

  protected cerrarPanel(): void {
    this.desengancharHoverCeldas();
    this.desengancharSincronizacionMeses();
    this.overlayRef?.dispose();
    this.overlayRef = null;
    this.abierto.set(false);
    this.previewDesde = null;
    this.previewHasta = null;
  }

  protected elegirAtajo(atajo: Atajo): void {
    const { desde, hasta } = atajo.calcular();
    this.desde = inicioDelDia(desde);
    this.hasta = finDelDia(hasta);
    this.desdeChange.emit(this.desde);
    this.hastaChange.emit(this.hasta);
    this.rangoCompleto.emit({ desde: this.desde, hasta: this.hasta });
    this.cerrarPanel();
  }

  protected hoverEntrarAtajo(atajo: Atajo): void {
    const { desde, hasta } = atajo.calcular();
    this.previewDesde = inicioDelDia(desde);
    this.previewHasta = finDelDia(hasta);
    this.repintarDom();
  }

  protected hoverSalirAtajo(): void {
    this.previewDesde = null;
    this.previewHasta = null;
    this.repintarDom();
  }

  // Click en cualquiera de los dos calendarios: primer click define el
  // inicio del rango; segundo click define el fin, APLICA y cierra.
  protected seleccionarDia(fecha: Date | null): void {
    if (!fecha) {
      return;
    }

    if (!this.eligiendoFin()) {
      this.seleccionDesde.set(inicioDelDia(fecha));
      this.seleccionHasta.set(null);
      this.eligiendoFin.set(true);
      this.previewDesde = null;
      this.previewHasta = null;
      this.repintarDom();
      return;
    }

    const inicio = this.seleccionDesde();
    if (inicio && fecha < inicio) {
      this.seleccionDesde.set(inicioDelDia(fecha));
      this.seleccionHasta.set(null);
      this.repintarDom();
      return;
    }

    this.seleccionHasta.set(finDelDia(fecha));
    this.eligiendoFin.set(false);

    this.desde = this.seleccionDesde();
    this.hasta = this.seleccionHasta();
    this.desdeChange.emit(this.desde);
    this.hastaChange.emit(this.hasta);
    this.rangoCompleto.emit({ desde: this.desde, hasta: this.hasta });
    this.cerrarPanel();
  }

  protected limpiar(): void {
    this.seleccionDesde.set(null);
    this.seleccionHasta.set(null);
    this.eligiendoFin.set(false);
    this.previewDesde = null;
    this.previewHasta = null;
    this.desde = null;
    this.hasta = null;
    this.desdeChange.emit(null);
    this.hastaChange.emit(null);
    this.rangoCompleto.emit({ desde: null, hasta: null });
    // Se pinta el DOM en limpio ANTES de cerrar (cerrarPanel destruye el
    // overlay, así que si no se limpia aquí no habría nada que pintar).
    this.repintarDom();
    this.cerrarPanel();
  }

  // true mientras se está moviendo el calendario "espejo" a mano, para no
  // entrar en un ping-pong infinito: mover el derecho también dispara su
  // propio stateChanges, que llamaría a onMesDerCambio, que movería el
  // izquierdo, que dispararía otra vez onMesIzqCambio, etc. Mientras
  // esta bandera está encendida, las suscripciones de ambos calendarios
  // (ver engancharSincronizacionMeses) ignoran el evento.
  private sincronizandoMeses = false;

  private onMesIzqCambio(fecha: Date): void {
    this.mesIzquierdo.set(new Date(fecha.getFullYear(), fecha.getMonth(), 1));
    const nuevoDerecho = this.sumarMes(this.mesIzquierdo(), 1);
    this.mesDerecho.set(nuevoDerecho);

    // [startAt] de mat-calendar solo se lee al crear el componente; para
    // mover un calendario YA creado hay que escribir su activeDate
    // directamente (tiene setter público, pero NO es un @Input() en esta
    // versión de Angular Material, así que no puede bindearse en el
    // template). Ese setter internamente solo hace
    // this._changeDetectorRef.markForCheck() — NO repinta de inmediato,
    // solo marca el componente para el PRÓXIMO ciclo de detección que
    // efectivamente corra. Por eso se llama a ApplicationRef.tick() justo
    // después: recorre toda la aplicación y SÍ procesa cualquier
    // componente marcado con markForCheck() en ese momento, forzando el
    // repintado inmediato del header y la grilla del calendario espejo.
    if (this.calendarioDer) {
      this.sincronizandoMeses = true;
      this.calendarioDer.activeDate = nuevoDerecho;
      this.ultimoMesDer = this.claveMes(nuevoDerecho);
      this.appRef.tick();
      this.sincronizandoMeses = false;
    }

    setTimeout(() => {
      this.engancharHoverCeldas();
      this.repintarDom();
    }, 0);
  }

  private onMesDerCambio(fecha: Date): void {
    this.mesDerecho.set(new Date(fecha.getFullYear(), fecha.getMonth(), 1));
    const nuevoIzquierdo = this.sumarMes(this.mesDerecho(), -1);
    this.mesIzquierdo.set(nuevoIzquierdo);

    if (this.calendarioIzq) {
      this.sincronizandoMeses = true;
      this.calendarioIzq.activeDate = nuevoIzquierdo;
      this.ultimoMesIzq = this.claveMes(nuevoIzquierdo);
      this.appRef.tick();
      this.sincronizandoMeses = false;
    }

    setTimeout(() => {
      this.engancharHoverCeldas();
      this.repintarDom();
    }, 0);
  }

  private sumarMes(fecha: Date, cantidad: number): Date {
    return new Date(fecha.getFullYear(), fecha.getMonth() + cantidad, 1);
  }

  private ultimosDias(n: number): { desde: Date; hasta: Date } {
    const hasta = new Date();
    const desde = new Date();
    desde.setDate(desde.getDate() - (n - 1));
    return { desde, hasta };
  }

  private rangoMes(offsetMeses: number): { desde: Date; hasta: Date } {
    const hoy = new Date();
    const desde = new Date(hoy.getFullYear(), hoy.getMonth() + offsetMeses, 1);
    const hasta = new Date(hoy.getFullYear(), hoy.getMonth() + offsetMeses + 1, 0);
    return { desde, hasta };
  }

  private ultimosMeses(n: number): { desde: Date; hasta: Date } {
    const hasta = new Date();
    const desde = new Date(hasta.getFullYear(), hasta.getMonth() - n, hasta.getDate());
    return { desde, hasta };
  }

  // ===== Hover en vivo + pintado directo del DOM =====

  private engancharHoverCeldas(): void {
    this.desengancharHoverCeldas();

    const wraps: Array<{ el?: ElementRef<HTMLElement>; mes: () => Date }> = [
      { el: this.calIzqWrap, mes: () => this.mesIzquierdo() },
      { el: this.calDerWrap, mes: () => this.mesDerecho() }
    ];

    for (const w of wraps) {
      const host = w.el?.nativeElement;
      if (!host) continue;

      const onOver = (ev: Event) => {
        const target = (ev.target as HTMLElement).closest('.mat-calendar-body-cell') as HTMLElement | null;
        if (!target) return;
        const numeroTexto = target.querySelector('.mat-calendar-body-cell-content')?.textContent?.trim();
        const dia = numeroTexto ? parseInt(numeroTexto, 10) : NaN;
        if (Number.isNaN(dia)) return;

        const base = w.mes();
        const fechaHover = new Date(base.getFullYear(), base.getMonth(), dia);

        const inicio = this.seleccionDesde();
        if (inicio && this.eligiendoFin()) {
          // Ya hay un día elegido y se está eligiendo el segundo: el
          // hover previsualiza el rango entre ambos (sin importar el
          // orden en que el cursor pase por las celdas).
          if (fechaHover >= inicio) {
            this.previewDesde = inicio;
            this.previewHasta = finDelDia(fechaHover);
          } else {
            this.previewDesde = inicioDelDia(fechaHover);
            this.previewHasta = finDelDia(inicio);
          }
          this.repintarDom();
        }
      };

      const onLeave = () => {
        if (this.eligiendoFin()) {
          this.previewDesde = null;
          this.previewHasta = null;
          this.repintarDom();
        }
      };

      host.addEventListener('mouseover', onOver);
      host.addEventListener('mouseleave', onLeave);
      this.listenersCeldas.push(() => {
        host.removeEventListener('mouseover', onOver);
        host.removeEventListener('mouseleave', onLeave);
      });
    }
  }

  private desengancharHoverCeldas(): void {
    this.listenersCeldas.forEach((quitar) => quitar());
    this.listenersCeldas = [];
  }

  // Pinta directamente las clases CSS de rango sobre las celdas YA
  // renderizadas de ambos calendarios, sin depender de change detection.
  // Prioridad: preview de hover (atajo o día) > selección confirmada.
  private repintarDom(): void {
    const desde = this.previewDesde ?? this.seleccionDesde();
    const hasta = this.previewHasta ?? this.seleccionHasta() ?? (this.previewDesde ? this.previewHasta : null);

    const wraps = [this.calIzqWrap?.nativeElement, this.calDerWrap?.nativeElement].filter(
      (x): x is HTMLElement => !!x
    );

    for (const host of wraps) {
      const celdas = host.querySelectorAll<HTMLElement>('.mat-calendar-body-cell');
      celdas.forEach((celda) => {
        CLASES_RANGO.forEach((c) => celda.classList.remove(c));

        if (!desde) {
          return;
        }

        const ariaLabel = celda.getAttribute('aria-label');
        const numeroTexto = celda.querySelector('.mat-calendar-body-cell-content')?.textContent?.trim();
        if (!numeroTexto) {
          return;
        }

        // El mes/año de esta celda se infiere de a qué wrapper pertenece
        // (izquierdo = mesIzquierdo, derecho = mesDerecho) — mismo truco
        // que engancharHoverCeldas, para no depender de parsear aria-label.
        const esIzquierdo = host === this.calIzqWrap?.nativeElement;
        const base = esIzquierdo ? this.mesIzquierdo() : this.mesDerecho();
        const dia = parseInt(numeroTexto, 10);
        if (Number.isNaN(dia)) {
          return;
        }
        const fechaCelda = new Date(base.getFullYear(), base.getMonth(), dia);

        const t = inicioDelDia(fechaCelda).getTime();
        const tDesde = inicioDelDia(desde).getTime();
        const tHasta = hasta ? inicioDelDia(hasta).getTime() : tDesde;

        if (t === tDesde && t === tHasta) {
          celda.classList.add('rango-dia', 'rango-unico');
        } else if (t === tDesde) {
          celda.classList.add('rango-dia', 'rango-inicio');
        } else if (t === tHasta) {
          celda.classList.add('rango-dia', 'rango-fin');
        } else if (t > tDesde && t < tHasta) {
          celda.classList.add('rango-dia', 'rango-medio');
        }
      });
    }
  }

  // Usado solo por [dateClass] para el pintado inicial de Angular (al
  // abrir el panel o cambiar de mes, antes de que repintarDom() corra en
  // el setTimeout); evita un parpadeo de celdas sin color por una
  // fracción de segundo. El repintado "real" en vivo lo hace repintarDom().
  protected dateClass = (fecha: Date): string => {
    const desde = this.seleccionDesde();
    const hasta = this.seleccionHasta();
    if (!desde) {
      return '';
    }
    const t = inicioDelDia(fecha).getTime();
    const tDesde = inicioDelDia(desde).getTime();
    const tHasta = hasta ? inicioDelDia(hasta).getTime() : tDesde;

    if (t === tDesde && t === tHasta) return 'rango-dia rango-unico';
    if (t === tDesde) return 'rango-dia rango-inicio';
    if (hasta && t === tHasta) return 'rango-dia rango-fin';
    if (t > tDesde && t < tHasta) return 'rango-dia rango-medio';
    return '';
  };

  ngOnDestroy(): void {
    this.desengancharHoverCeldas();
    this.desengancharSincronizacionMeses();
    this.overlayRef?.dispose();
  }
}
