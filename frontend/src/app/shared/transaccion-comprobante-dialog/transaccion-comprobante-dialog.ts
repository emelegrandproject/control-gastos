// ============================================================
// REEMPLAZA: src/app/shared/transaccion-comprobante-dialog/transaccion-comprobante-dialog.ts
// ============================================================
//
// Flujo:
// 1. Usuario sube un archivo PDF y/o un XML del CFDI.
// 2. Si sube el XML, se parsea en el navegador (cfdi-parser.ts) para
//    extraer Uuid, RFCs, nombres, ClaveProductoServicio, subtotal, total,
//    IVA, y se precargan los campos del formulario (editable después).
// 3. Al tener ClaveProductoServicio (del XML o escrita a mano), se
//    consulta obtenerOpcionesTipoGasto() para resolver el Tipo de Gasto.
// 4. Se suben los archivos a /archivos/comprobantes-transaccion
//    (uno por cada uno que exista) y se llama agregarComprobante() con
//    las rutas resultantes + los datos del formulario.
//
// Cambio de esta entrega (3 dic 2026): en cuanto el XML se parsea EXITOSAMENTE
// y autocompleta los campos, todos quedan de solo lectura (deshabilitados)
// excepto "Tipo de gasto" — para evitar que el usuario manipule a mano
// datos que ya vinieron del propio CFDI (uuid, RFCs, montos...). "Tipo de
// gasto" queda editable siempre porque NO viene del XML: se resuelve aparte
// contra el catálogo SAT y, cuando la clave tiene más de una opción posible,
// el propio usuario debe elegir cuál aplica.
// Si el XML falla al parsearse (CfdiParseError), los campos NO se bloquean:
// ahí sí se espera que el usuario los llene a mano, como ya hacía el aviso
// "Puedes llenar los campos manualmente".
//
// Segundo cambio de esta entrega (3 dic 2026, mismo día): ahora PDF y XML
// son AMBOS obligatorios siempre para guardar un comprobante de
// Comprobación (antes bastaba con uno solo) — mensajes específicos según
// cuál falte. Además, errorMensajeHtml() convierte el mensaje de error del
// backend (que puede traer \n y las etiquetas fijas "Transacción:"/
// "Marca:"/"Proyecto:") en HTML seguro: escapa cualquier dato variable
// (folio, nombre de marca/proyecto) antes de insertarlo, y solo pone en
// <strong> las 3 etiquetas fijas — nunca texto que venga de otra fuente.
//
// Fix de esta entrega (4 dic 2026): AgregarComprobantePayload ahora exige
// rutaArchivoFichas (campo nuevo, exclusivo de la evidencia de devolución
// de Remanente — ver transaccion-remanente-dialog.ts). Este diálogo es
// para comprobación normal con CFDI y nunca usa ese campo, así que se
// manda explícitamente en null.

import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { TransaccionesService } from '../../core/services/transacciones';
import { Transaccion, OpcionTipoGasto, AgregarComprobantePayload } from '../../core/models/transaccion.models';
import { parsearCfdi, leerArchivoComoTexto, CfdiParseError } from '../../core/utils/cfdi-parser';

export interface TransaccionComprobanteDialogData {
  transaccion: Transaccion;
}

@Component({
  selector: 'app-transaccion-comprobante-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './transaccion-comprobante-dialog.html',
  styleUrl: './transaccion-comprobante-dialog.scss'
})
export class TransaccionComprobanteDialog {
  private readonly fb = inject(FormBuilder);
  private readonly transaccionesService = inject(TransaccionesService);
  private readonly dialogRef = inject(MatDialogRef<TransaccionComprobanteDialog, boolean>);
  protected readonly data = inject<TransaccionComprobanteDialogData>(MAT_DIALOG_DATA);

  protected readonly guardando = signal(false);
  protected readonly leyendoXml = signal(false);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly avisoXml = signal<string | null>(null);

  // Convierte errorMensaje() (texto plano con \n, que puede traer las
  // etiquetas fijas "Transacción:"/"Marca:"/"Proyecto:" del mensaje de Uuid
  // duplicado del backend) en HTML seguro para [innerHTML]:
  // 1. Escapa TODO el texto primero (incluye cualquier dato variable que
  //    venga del backend — folio, nombre de marca/proyecto — nunca se
  //    inserta como HTML crudo).
  // 2. Solo después, sobre el texto ya escapado, envuelve en <strong>
  //    las 3 etiquetas fijas (coincidencia literal, no HTML del backend).
  // 3. Convierte \n en <br> para respetar los saltos de línea.
  protected readonly errorMensajeHtml = computed(() => {
    const mensaje = this.errorMensaje();
    if (!mensaje) {
      return null;
    }

    const escapado = mensaje
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;');

    const conNegritas = escapado
      .replace(/^(Transacción:|Marca:|Proyecto:)/gm, '<strong>$1</strong>');

    return conNegritas.replace(/\n/g, '<br>');
  });

  protected readonly opcionesTipoGasto = signal<OpcionTipoGasto[]>([]);
  protected readonly buscandoTipoGasto = signal(false);

  // true en cuanto el XML se parseó con éxito y autocompletó el
  // formulario: a partir de ahí todos los campos quedan de solo lectura
  // excepto "Tipo de gasto" (ver comentario arriba del archivo).
  protected readonly camposBloqueadosPorXml = signal(false);

  // Nombres de todos los FormControls del formulario EXCEPTO
  // tipoGastoIdElegido — se usa para deshabilitar/habilitar en bloque sin
  // tener que listar cada control a mano en dos lugares distintos.
  private readonly controlesBloqueablesPorXml = [
    'uuid', 'rfcEmisor', 'nombreEmisor', 'rfcReceptor', 'nombreReceptor',
    'claveProductoServicio', 'subtotal', 'importeIva', 'tasaIva',
    'totalImpuestosTrasladados', 'total'
  ] as const;

  protected archivoPdf: File | null = null;
  protected archivoXml: File | null = null;
  protected nombreArchivoPdf = signal<string | null>(null);
  protected nombreArchivoXml = signal<string | null>(null);

  protected readonly formulario = this.fb.nonNullable.group({
    uuid: ['', [Validators.required]],
    rfcEmisor: ['', [Validators.required]],
    nombreEmisor: [''],
    rfcReceptor: ['', [Validators.required]],
    nombreReceptor: [''],
    claveProductoServicio: [''],
    subtotal: ['', [Validators.required]],
    importeIva: [''],
    tasaIva: [''],
    totalImpuestosTrasladados: [''],
    total: ['', [Validators.required]],
    tipoGastoIdElegido: this.fb.control<number | null>(null, [Validators.required])
  });

  protected seleccionarArchivo(tipo: 'pdf' | 'xml', evento: Event): void {
    const input = evento.target as HTMLInputElement;
    const archivo = input.files?.[0] ?? null;
    if (!archivo) {
      return;
    }

    if (tipo === 'pdf') {
      this.archivoPdf = archivo;
      this.nombreArchivoPdf.set(archivo.name);
      return;
    }

    this.archivoXml = archivo;
    this.nombreArchivoXml.set(archivo.name);
    this.procesarXml(archivo);
  }

  private procesarXml(archivo: File): void {
    this.errorMensaje.set(null);
    this.avisoXml.set(null);
    this.leyendoXml.set(true);

    leerArchivoComoTexto(archivo)
      .then((contenido) => {
        const datos = parsearCfdi(contenido);

        this.formulario.patchValue({
          uuid: datos.uuid,
          rfcEmisor: datos.rfcEmisor,
          nombreEmisor: datos.nombreEmisor ?? '',
          rfcReceptor: datos.rfcReceptor,
          nombreReceptor: datos.nombreReceptor ?? '',
          claveProductoServicio: datos.claveProductoServicio ?? '',
          subtotal: String(datos.subtotal ?? ''),
          importeIva: datos.importeIva != null ? String(datos.importeIva) : '',
          tasaIva: datos.tasaIva != null ? String(datos.tasaIva) : '',
          totalImpuestosTrasladados:
            datos.totalImpuestosTrasladados != null ? String(datos.totalImpuestosTrasladados) : '',
          total: String(datos.total ?? '')
        });

        this.leyendoXml.set(false);
        this.bloquearCamposPorXml();

        if (datos.claveProductoServicio) {
          this.buscarTipoGasto(datos.claveProductoServicio);
        }
      })
      .catch((err) => {
        this.leyendoXml.set(false);
        // Parseo fallido: los campos NO se bloquean, porque aquí es donde
        // sí se espera que el usuario los llene a mano.
        if (err instanceof CfdiParseError) {
          this.avisoXml.set(
            `No se pudo leer el XML automáticamente (${err.message}). Puedes llenar los campos manualmente.`
          );
        } else {
          this.avisoXml.set('No se pudo leer el XML automáticamente. Puedes llenar los campos manualmente.');
        }
      });
  }

  // Deshabilita todos los controles del formulario excepto
  // tipoGastoIdElegido (que siempre debe poder elegirse/corregirse) y
  // marca camposBloqueadosPorXml para que la plantilla pueda mostrar un
  // aviso si hace falta.
  private bloquearCamposPorXml(): void {
    for (const nombre of this.controlesBloqueablesPorXml) {
      this.formulario.controls[nombre].disable();
    }
    this.camposBloqueadosPorXml.set(true);
  }

  protected buscarTipoGastoDesdeClave(): void {
    const clave = this.formulario.controls.claveProductoServicio.value;
    if (clave) {
      this.buscarTipoGasto(clave);
    }
  }

  private buscarTipoGasto(clave: string): void {
    this.buscandoTipoGasto.set(true);
    this.transaccionesService.obtenerOpcionesTipoGasto(clave).subscribe({
      next: (respuesta) => {
        this.opcionesTipoGasto.set(respuesta.opciones);
        this.buscandoTipoGasto.set(false);

        if (respuesta.opciones.length === 1) {
          this.formulario.controls.tipoGastoIdElegido.setValue(respuesta.opciones[0].tipoDeGastoId);
        }
      },
      error: () => {
        this.buscandoTipoGasto.set(false);
        this.opcionesTipoGasto.set([]);
      }
    });
  }

  protected guardar(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    // PDF y XML son AMBOS obligatorios (cambio 3 dic 2026): antes bastaba
    // con uno solo, pero eso dejaba pasar comprobantes incompletos. Se
    // revisa XML primero porque sin él tampoco se pudo autocompletar/
    // validar el resto del formulario.
    if (!this.archivoXml) {
      this.errorMensaje.set('Favor de subir XML');
      return;
    }

    if (!this.archivoPdf) {
      this.errorMensaje.set('Favor de subir PDF');
      return;
    }

    this.errorMensaje.set(null);
    this.guardando.set(true);

    const subidaPdf = this.archivoPdf ? this.subirArchivo(this.archivoPdf) : Promise.resolve<string | null>(null);
    const subidaXml = this.archivoXml ? this.subirArchivo(this.archivoXml) : Promise.resolve<string | null>(null);

    Promise.all([subidaPdf, subidaXml])
      .then(([rutaPdf, rutaXml]) => {
        const valores = this.formulario.getRawValue();

        const payload: AgregarComprobantePayload = {
          tipoComprobante: 'Comprobacion',
          rutaArchivoXml: rutaXml,
          rutaArchivoPdf: rutaPdf,
          // Este diálogo nunca maneja evidencia de Remanente.
          rutaArchivoFichas: null,
          uuid: valores.uuid || null,
          rfcEmisor: valores.rfcEmisor || null,
          nombreEmisor: valores.nombreEmisor || null,
          rfcReceptor: valores.rfcReceptor || null,
          nombreReceptor: valores.nombreReceptor || null,
          claveProductoServicio: valores.claveProductoServicio || null,
          subtotal: valores.subtotal ? Number(valores.subtotal) : null,
          total: valores.total ? Number(valores.total) : null,
          totalImpuestosTrasladados: valores.totalImpuestosTrasladados ? Number(valores.totalImpuestosTrasladados) : null,
          importeIva: valores.importeIva ? Number(valores.importeIva) : null,
          tasaIva: valores.tasaIva ? Number(valores.tasaIva) : null,
          tipoGastoIdElegido: valores.tipoGastoIdElegido
        };

        this.transaccionesService.agregarComprobante(this.data.transaccion.id, payload).subscribe({
          next: () => {
            this.guardando.set(false);
            this.dialogRef.close(true);
          },
          error: (err) => {
            this.guardando.set(false);
            this.errorMensaje.set(err?.error?.mensaje ?? 'No se pudo agregar el comprobante.');
          }
        });
      })
      .catch(() => {
        this.guardando.set(false);
        this.errorMensaje.set('No se pudo subir uno de los archivos. Intenta de nuevo.');
      });
  }

  private subirArchivo(archivo: File): Promise<string> {
    return new Promise((resolve, reject) => {
      this.transaccionesService.subirComprobante(archivo).subscribe({
        next: (respuesta) => resolve(respuesta.url),
        error: (err) => reject(err)
      });
    });
  }

  protected cancelar(): void {
    this.dialogRef.close(false);
  }
}
