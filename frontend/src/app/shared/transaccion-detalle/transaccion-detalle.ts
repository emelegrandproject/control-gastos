// ============================================================
// REEMPLAZA el archivo existente en:
// src/app/shared/transaccion-detalle/transaccion-detalle.ts
// ============================================================
// Cambio de esta entrega (2 dic 2026): vista previa de comprobantes
// (PDF/XML) debajo de "Justificación".
//
// - Por cada comprobante con rutaArchivoPdf y/o rutaArchivoXml, se
//   muestra una caja de 300x300px (PDF: <iframe> nativo del navegador;
//   XML: también en <iframe>, el navegador lo muestra como árbol de
//   texto — no tiene un visor "bonito" nativo, pero sí es legible).
// - Cada caja tiene un ícono "minimizar" arriba a la derecha que la
//   colapsa a 70x70px (vuelve a expandir con el mismo ícono).
// - Clic en la vista previa (no en el ícono de minimizar) abre un
//   modal con el archivo a su tamaño real, con un componente mínimo
//   definido aquí mismo (TransaccionArchivoModal), ya que solo lo usa
//   este componente.
// - La URL completa del archivo se arma con CatalogosService.urlArchivo(),
//   el mismo helper que ya usan los logos de Banco/Compañía/Marca.
//
// El resto del componente (acciones, historial, etiquetas de estado)
// no cambió de lógica.
//
// Cambio de esta entrega (3 dic 2026): los archivos adjuntos ahora
// arrancan MINIMIZADOS (70x70) por defecto al abrir el detalle — antes
// arrancaban expandidos (300x300). El usuario los expande manualmente con
// el ícono. Ver el comentario sobre "expandidos" (antes "minimizados",
// invertido) más abajo.
//
// Cambio de esta entrega (7 dic 2026, Caso 4 punto 5): nuevo estado
// 'Reactivar' en etiquetaEstado/claseEstado, y puedeRegistrarRemanente()
// ahora también lo excluye (mismo motivo que ya excluía 'Descuento').
// ============================================================

import { Component, EventEmitter, Input, Output, inject, signal, computed } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatDialog, MatDialogModule, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { Transaccion, TransaccionHistorial, TransaccionComprobante } from '../../core/models/transaccion.models';
import { CatalogosService } from '../../core/services/catalogos';
import { TransaccionComprobanteDialog, TransaccionComprobanteDialogData } from '../transaccion-comprobante-dialog/transaccion-comprobante-dialog';
import { TransaccionRemanenteDialog, TransaccionRemanenteDialogData } from '../transaccion-remanente-dialog/transaccion-remanente-dialog';
import { TransaccionEditarDialog, TransaccionEditarDialogData } from '../transaccion-editar-dialog/transaccion-editar-dialog';
import { TransaccionCancelarDialog, TransaccionCancelarDialogData } from '../transaccion-cancelar-dialog/transaccion-cancelar-dialog';

// ===== Modal de archivo a tamaño real =====
// Componente mínimo, definido en este mismo archivo porque solo lo usa
// TransaccionDetalle. Muestra el PDF/XML en un <iframe> grande, con un
// enlace de respaldo para abrirlo en pestaña nueva (útil si el visor
// embebido del navegador no renderiza bien el XML).
export interface TransaccionArchivoModalData {
  url: string;
  tipo: 'pdf' | 'xml';
  nombre: string;
}

@Component({
  selector: 'app-transaccion-archivo-modal',
  imports: [MatDialogModule, MatButtonModule, MatIconModule],
  template: `
    <h2 mat-dialog-title>{{ data.nombre }}</h2>
    <mat-dialog-content class="archivo-modal__contenido">
      <iframe [src]="urlSegura" class="archivo-modal__iframe"></iframe>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <a mat-stroked-button [href]="data.url" target="_blank" rel="noopener">
        <mat-icon>open_in_new</mat-icon> Abrir en pestaña nueva
      </a>
      <button mat-flat-button color="primary" mat-dialog-close>Cerrar</button>
    </mat-dialog-actions>
  `,
  styles: [`
    .archivo-modal__contenido {
      width: min(90vw, 900px);
      height: min(80vh, 1100px);
      padding: 0;
      display: flex;
    }
    .archivo-modal__iframe {
      flex: 1;
      width: 100%;
      height: 100%;
      border: none;
    }
  `]
})
export class TransaccionArchivoModal {
  protected readonly data = inject<TransaccionArchivoModalData>(MAT_DIALOG_DATA);
  private readonly sanitizer = inject(DomSanitizer);

  // bypassSecurityTrustResourceUrl es seguro aquí porque data.url siempre
  // viene de CatalogosService.urlArchivo(), que apunta al propio backend
  // del proyecto (nunca a una URL arbitraria capturada del usuario).
  protected readonly urlSegura: SafeResourceUrl = this.sanitizer.bypassSecurityTrustResourceUrl(this.data.url);
}

// ===== Componente principal =====

interface ComprobanteArchivoVista {
  comprobante: TransaccionComprobante;
  tipo: 'pdf' | 'xml';
  url: string;
  urlSegura: SafeResourceUrl;
  nombre: string;
  key: string;
}

@Component({
  selector: 'app-transaccion-detalle',
  imports: [
    MatButtonModule,
    MatCardModule,
    MatChipsModule,
    MatIconModule,
    MatTooltipModule,
    CurrencyPipe,
    DatePipe
  ],
  templateUrl: './transaccion-detalle.html',
  styleUrl: './transaccion-detalle.scss'
})
export class TransaccionDetalle {
  private readonly dialog = inject(MatDialog);
  private readonly catalogosService = inject(CatalogosService);
  private readonly sanitizer = inject(DomSanitizer);

  @Input({ required: true }) transaccion!: Transaccion;

  // Usado por transacciones-admin (24 nov 2026): el Administrador/Finanzas
  // solo necesita VER el detalle (montos, historial, comprobantes), no
  // puede editar/reenviar, agregar comprobante, registrar remanente ni
  // eliminar — esas acciones son exclusivas del dueño de la transacción
  // (mi-transaccion). En true, se oculta por completo el bloque de
  // botones de acción, sin tocar nada más del componente.
  @Input() soloLectura = false;

  // Se guarda el valor crudo en una señal y se expone ordenado vía
  // computed() — así el orden (más reciente primero) se recalcula solo
  // cuando llega un nuevo historial, sin depender de que el backend lo
  // entregue ya en ese orden.
  private readonly historialCrudo = signal<TransaccionHistorial[]>([]);

  @Input()
  set historial(valor: TransaccionHistorial[]) {
    this.historialCrudo.set(valor ?? []);
  }

  protected readonly historialOrdenado = computed(() => {
    return [...this.historialCrudo()].sort((a, b) =>
      new Date(b.fechaEvento).getTime() - new Date(a.fechaEvento).getTime()
    );
  });

  // Emitido cuando una acción (editar/comprobante/remanente/eliminar) se
  // completó con éxito — el padre (mi-transaccion) debe recargar el
  // listado y, si el offcanvas estaba mostrando esta misma transacción,
  // refrescar sus datos o cerrarlo (p. ej. tras eliminar).
  @Output() actualizado = new EventEmitter<void>();

  // ===== Vista previa de comprobantes =====

  // Una entrada por archivo (un comprobante puede tener PDF y XML a la
  // vez: entran dos entradas, una por tipo). Se recalcula cada vez que
  // cambia transaccion.comprobantes.
  protected readonly archivosComprobantes = computed<ComprobanteArchivoVista[]>(() => {
    const comprobantes = this.transaccion?.comprobantes ?? [];
    const archivos: ComprobanteArchivoVista[] = [];

    for (const comprobante of comprobantes) {
      if (comprobante.rutaArchivoPdf) {
        const url = this.catalogosService.urlArchivo(comprobante.rutaArchivoPdf)!;
        archivos.push({
          comprobante,
          tipo: 'pdf',
          url,
          urlSegura: this.sanitizer.bypassSecurityTrustResourceUrl(url),
          nombre: this.nombreComprobante(comprobante, 'pdf'),
          key: `${comprobante.id}-pdf`
        });
      }
      if (comprobante.rutaArchivoXml) {
        const url = this.catalogosService.urlArchivo(comprobante.rutaArchivoXml)!;
        archivos.push({
          comprobante,
          tipo: 'xml',
          url,
          urlSegura: this.sanitizer.bypassSecurityTrustResourceUrl(url),
          nombre: this.nombreComprobante(comprobante, 'xml'),
          key: `${comprobante.id}-xml`
        });
      }
    }

    return archivos;
  });

  // Set de keys ("<comprobanteId>-pdf"/"-xml") que el usuario EXPANDIÓ
  // manualmente (300x300). Invertido respecto a la versión anterior
  // (antes se guardaban las minimizadas, y todo empezaba expandido): ahora
  // todo arranca minimizado (70x70) por defecto (cambio 3 dic 2026,
  // petición explícita), y solo lo que el usuario expande a mano queda
  // fuera de ese estado por defecto — así un comprobante nuevo que
  // aparezca después (tras agregar otro) también nace minimizado sin
  // necesitar sincronizar nada extra.
  private readonly expandidos = signal<Set<string>>(new Set());

  protected estaMinimizado(key: string): boolean {
    return !this.expandidos().has(key);
  }

  protected alternarMinimizado(key: string, evento: Event): void {
    // Evita que el clic en el ícono de minimizar también dispare el
    // (click) de la caja completa, que abriría el modal.
    evento.stopPropagation();

    const actuales = new Set(this.expandidos());
    if (actuales.has(key)) {
      actuales.delete(key);
    } else {
      actuales.add(key);
    }
    this.expandidos.set(actuales);
  }

  protected abrirArchivo(archivo: ComprobanteArchivoVista): void {
    this.dialog.open(TransaccionArchivoModal, {
      maxWidth: '95vw',
      maxHeight: '95vh',
      data: { url: archivo.url, tipo: archivo.tipo, nombre: archivo.nombre } satisfies TransaccionArchivoModalData
    });
  }

  private nombreComprobante(comprobante: TransaccionComprobante, tipo: 'pdf' | 'xml'): string {
    const base = comprobante.tipoComprobante === 'Remanente'
      ? 'Devolución de remanente'
      : (comprobante.rfcEmisor ?? 'Comprobante');
    return `${base}.${tipo}`;
  }

  // ===== Resto del componente (sin cambios de lógica) =====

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
      Solicitada: 'estado-neutro',
      Aprobada: 'estado-info',
      Depositada: 'estado-info',
      Comprobada: 'estado-ok',
      Cerrada: 'estado-ok',
      Rechazada: 'estado-error',
      PendienteCatalogoSat: 'estado-advertencia',
      SaldoPendiente: 'estado-advertencia',
      Descuento: 'estado-error',
      Cancelada: 'estado-neutro',
      // Caso 4, punto 5 (7 dic 2026).
      Reactivar: 'estado-advertencia'
    };
    return clases[estado] ?? 'estado-neutro';
  }

  protected etiquetaEvento(tipoEvento: string): string {
    const etiquetas: Record<string, string> = {
      Creada: 'Transacción creada',
      Aprobada: 'Aprobada',
      Rechazada: 'Rechazada',
      EditadaYReenviada: 'Editada y reenviada',
      Depositada: 'Depósito registrado',
      Comprobada: 'Comprobación registrada',
      RemanenteComprobado: 'Remanente comprobado',
      Cerrada: 'Transacción cerrada',
      MarcadaParaDescuento: 'Marcada para descuento de nómina',
      ReactivadaPorAdministrador: 'Reactivada',
      Cancelada: 'Eliminada por el usuario'
    };
    return etiquetas[tipoEvento] ?? tipoEvento;
  }

  protected editarYReenviar(): void {
    const dialogRef = this.dialog.open(TransaccionEditarDialog, {
      width: '560px',
      maxWidth: '95vw',
      data: { transaccion: this.transaccion } satisfies TransaccionEditarDialogData
    });

    dialogRef.afterClosed().subscribe((actualizada) => {
      if (actualizada) {
        this.actualizado.emit();
      }
    });
  }

  protected eliminarSolicitud(): void {
    const dialogRef = this.dialog.open(TransaccionCancelarDialog, {
      width: '480px',
      maxWidth: '95vw',
      data: { transaccion: this.transaccion } satisfies TransaccionCancelarDialogData
    });

    dialogRef.afterClosed().subscribe((eliminada) => {
      if (eliminada) {
        this.actualizado.emit();
      }
    });
  }

  protected agregarComprobante(): void {
    const dialogRef = this.dialog.open(TransaccionComprobanteDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: { transaccion: this.transaccion } satisfies TransaccionComprobanteDialogData
    });

    dialogRef.afterClosed().subscribe((registrado) => {
      if (registrado) {
        this.actualizado.emit();
      }
    });
  }

  protected registrarRemanente(): void {
    const dialogRef = this.dialog.open(TransaccionRemanenteDialog, {
      width: '520px',
      maxWidth: '95vw',
      data: { transaccion: this.transaccion } satisfies TransaccionRemanenteDialogData
    });

    dialogRef.afterClosed().subscribe((registrado) => {
      if (registrado) {
        this.actualizado.emit();
      }
    });
  }

  // El botón "Remanente" solo aplica cuando SÍ hay un remanente pendiente
  // de devolver (TipoDiferenciaComprobacion = Remanente con MontoDiferencia > 0),
  // tanto en SaldoPendiente como si el usuario sigue en Depositada/PendienteCatalogoSat
  // comprobando poco a poco (regla acordada 19-20 nov 2026).
  //
  // Corrección Task #186 (6 dic 2026): se excluye explícitamente el estado
  // 'Descuento' — ahí TipoDiferenciaComprobacion sigue siendo 'Remanente'
  // y MontoDiferencia sigue siendo mayor a 0 (el job de descuentos no los
  // cambia, solo bloquea el módulo), así que sin esta exclusión el botón
  // seguía apareciendo aunque el módulo de comprobación ya está bloqueado
  // y solo un Administrador/Finanzas puede reactivarla.
  //
  // Corrección Caso 4 punto 5 (7 dic 2026): se excluye también 'Reactivar'
  // por el mismo motivo — mientras hay una solicitud de reactivación en
  // espera de respuesta, el módulo de comprobación sigue bloqueado, así
  // que el botón tampoco debe aparecer ahí.
  protected puedeRegistrarRemanente(): boolean {
    const t = this.transaccion;
    return !!t && t.estado !== 'Descuento' && t.estado !== 'Reactivar'
      && t.tipoDiferenciaComprobacion === 'Remanente' && (t.montoDiferencia ?? 0) > 0;
  }

  protected puedeAgregarComprobante(): boolean {
    const t = this.transaccion;
    if (!t) {
      return false;
    }
    return ['Depositada', 'PendienteCatalogoSat', 'SaldoPendiente'].includes(t.estado);
  }

  protected puedeEditarYReenviar(): boolean {
    const t = this.transaccion;
    return !!t && t.estado === 'Rechazada' && t.permiteEditarYReenviar === true;
  }

  // "Eliminar solicitud": solo mientras sigue en Solicitada, antes de que
  // cualquier Aprobador la toque (acordado 21 nov 2026).
  protected puedeEliminar(): boolean {
    const t = this.transaccion;
    return !!t && t.estado === 'Solicitada';
  }
}
