// ============================================================
// ARCHIVO NUEVO — crear en:
// src/app/core/utils/cfdi-parser.ts
// ============================================================
//
// Lee un archivo XML de un CFDI 4.0 (factura electrónica mexicana) en el
// propio navegador (sin backend) usando DOMParser nativo, y extrae los
// datos que necesita el formulario de "Agregar comprobante": Uuid, RFCs,
// nombres, clave de producto/servicio SAT, montos e IVA.
//
// NO intenta validar el sello digital ni la vigencia del CFDI ante el
// SAT — solo lee el contenido del archivo tal como viene, para
// precargar el formulario. La validez real de la factura es
// responsabilidad del usuario/proceso contable de la empresa.

import { DatosCfdiExtraidos } from '../models/transaccion.models';

export class CfdiParseError extends Error {}

const NS_CFDI = 'http://www.sat.gob.mx/cfd/4';
const NS_TFD = 'http://www.sat.gob.mx/TimbreFiscalDigital';

/**
 * Lee el contenido de texto de un archivo .xml de CFDI 4.0 y devuelve los
 * datos ya normalizados para precargar "Agregar comprobante". Lanza
 * CfdiParseError con un mensaje entendible por el usuario si el archivo
 * no es un CFDI válido o le falta algo indispensable (Uuid, Total).
 */
export function parsearCfdi(contenidoXml: string): DatosCfdiExtraidos {
  let doc: Document;
  try {
    doc = new DOMParser().parseFromString(contenidoXml, 'application/xml');
  } catch {
    throw new CfdiParseError('El archivo no es un XML válido.');
  }

  const errorParseo = doc.querySelector('parsererror');
  if (errorParseo) {
    throw new CfdiParseError('El archivo no es un XML válido.');
  }

  const comprobante = buscarUnico(doc, NS_CFDI, 'Comprobante');
  if (!comprobante) {
    throw new CfdiParseError('El archivo no parece ser un CFDI (no se encontró el nodo Comprobante). Verifica que sea el XML correcto, versión 4.0.');
  }

  const emisor = buscarUnico(comprobante, NS_CFDI, 'Emisor');
  const receptor = buscarUnico(comprobante, NS_CFDI, 'Receptor');
  const timbre = buscarUnico(doc, NS_TFD, 'TimbreFiscalDigital');

  const uuid = timbre?.getAttribute('UUID');
  if (!uuid) {
    throw new CfdiParseError('El XML no tiene timbre fiscal (UUID). Verifica que sea el XML timbrado, no un borrador.');
  }

  const rfcEmisor = emisor?.getAttribute('Rfc');
  const rfcReceptor = receptor?.getAttribute('Rfc');
  if (!rfcEmisor || !rfcReceptor) {
    throw new CfdiParseError('El XML no tiene los RFC de emisor/receptor. Verifica que sea el archivo correcto.');
  }

  const subtotalTexto = comprobante.getAttribute('SubTotal');
  const totalTexto = comprobante.getAttribute('Total');
  if (!totalTexto) {
    throw new CfdiParseError('El XML no tiene el campo Total. Verifica que sea el archivo correcto.');
  }

  // La clave de producto/servicio se toma del primer Concepto. Si el CFDI
  // trae varios conceptos con claves distintas, se usa el primero — el
  // usuario puede corregirlo manualmente en el formulario si no aplica.
  const primerConcepto = buscarUnico(comprobante, NS_CFDI, 'Conceptos', 'Concepto');
  const claveProductoServicio = primerConcepto?.getAttribute('ClaveProdServ');
  if (!claveProductoServicio) {
    throw new CfdiParseError('No se encontró la clave de producto/servicio SAT en los conceptos del XML.');
  }

  // IVA: se toma el primer Traslado de impuesto (lo normal para
  // comprobantes de gastos). Si no hay impuestos trasladados (ej. tasa
  // 0%, o CFDI sin impuestos), queda en null — el usuario revisa.
  const traslado = buscarUnico(comprobante, NS_CFDI, 'Impuestos', 'Traslados', 'Traslado');
  const importeIvaTexto = traslado?.getAttribute('Importe');
  const tasaIvaTexto = traslado?.getAttribute('TasaOCuota');
  const totalImpuestosTrasladadosTexto = buscarUnico(comprobante, NS_CFDI, 'Impuestos')?.getAttribute('TotalImpuestosTrasladados');

  return {
    uuid,
    rfcEmisor,
    nombreEmisor: emisor?.getAttribute('Nombre') ?? null,
    rfcReceptor,
    nombreReceptor: receptor?.getAttribute('Nombre') ?? null,
    claveProductoServicio,
    subtotal: parsearDecimal(subtotalTexto) ?? 0,
    total: parsearDecimal(totalTexto) ?? 0,
    totalImpuestosTrasladados: parsearDecimal(totalImpuestosTrasladadosTexto),
    importeIva: parsearDecimal(importeIvaTexto),
    tasaIva: parsearDecimal(tasaIvaTexto)
  };
}

/**
 * Navega una cadena de nodos hijos por namespace + nombre local, todos
 * dentro del mismo namespace cfdi (o tfd para el timbre). Devuelve el
 * primer match encontrado en cada nivel, o null si no existe.
 */
function buscarUnico(raiz: Element | Document, namespace: string, ...nombres: string[]): Element | null {
  let actual: Element | Document = raiz;
  for (const nombre of nombres) {
    const hijos = actual instanceof Document ? actual.documentElement?.children : actual.children;
    if (!hijos) {
      return null;
    }
    let encontrado: Element | null = null;
    for (const hijo of Array.from(hijos)) {
      if (hijo.localName === nombre) {
        encontrado = hijo;
        break;
      }
    }
    // El timbre fiscal vive dentro de Complemento, no directo en
    // Comprobante; buscarlo con getElementsByTagNameNS cubre ese caso
    // (y cualquier otro nodo anidado más profundo) sin tener que listar
    // toda la jerarquía intermedia (Complemento) explícitamente.
    if (!encontrado) {
      const doc = actual instanceof Document ? actual : actual.ownerDocument;
      const porNs = doc?.getElementsByTagNameNS(namespace, nombre);
      if (porNs && porNs.length > 0) {
        encontrado = porNs[0];
      }
    }
    if (!encontrado) {
      return null;
    }
    actual = encontrado;
  }
  return actual instanceof Document ? null : actual;
}

function parsearDecimal(valor: string | null | undefined): number | null {
  if (!valor) {
    return null;
  }
  const numero = Number(valor);
  return Number.isFinite(numero) ? numero : null;
}

/**
 * Lee un File (seleccionado por <input type="file">) como texto UTF-8.
 * Envuelto en Promise para poder usarse con async/await en el componente.
 */
export function leerArchivoComoTexto(archivo: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const lector = new FileReader();
    lector.onload = () => resolve(lector.result as string);
    lector.onerror = () => reject(new CfdiParseError('No se pudo leer el archivo.'));
    lector.readAsText(archivo, 'utf-8');
  });
}
