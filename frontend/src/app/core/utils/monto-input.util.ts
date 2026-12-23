// ============================================================
// ARCHIVO NUEVO — crear en:
// src/app/core/utils/monto-input.util.ts
// (nueva carpeta "utils" dentro de core/, al lado de services/ y models/)
// ============================================================
//
// Helper compartido para campos de captura de monto (dinero) en TODA la
// app: "Monto depositado", "Monto a aprobar", "Presupuesto total" y
// "Cuota individual" (5 dic 2026, feedback por video del usuario).
//
// Comportamiento acordado ("type-to-replace"):
//   - Clic / foco en el campo: no hace nada. El campo se queda mostrando
//     su valor actual ya formateado (ej. "$7,000.00").
//   - Al teclear el PRIMER dígito después de eso: se descarta todo el
//     valor anterior y se empieza un número nuevo solo con ese dígito.
//   - Cada dígito siguiente se agrega a la derecha, como una
//     calculadora/báscula: escribes 1, 2, 5 → ves "$1.25".
//   - Backspace borra el último dígito capturado (no el último carácter
//     visual, que podría ser una coma o el punto).
//   - El signo "$" y las comas de miles se ven SIEMPRE, incluso mientras
//     se escribe (no solo al salir del campo).
//
// Por qué (keydown) y no (input): con (input) el navegador ya insertó o
// borró texto en el campo antes de que nuestro código corra, y hay que
// pelear con la posición del cursor para deshacer eso. Con (keydown) +
// preventDefault() nosotros decidimos el valor final desde cero cada
// vez — no hay posición de cursor que mantener, porque el campo siempre
// se reconstruye completo. Esto es justo lo que evita el problema que
// tenía el enfoque anterior (formatearMonto en input + reformateo en
// blur, donde para corregir un valor había que borrar todo el campo).
//
// Los "dígitos capturados" se guardan en centavos (string de puros
// dígitos, sin punto) en un WeakMap aparte, indexado por el FormControl
// real — el FormControl solo recibe el texto YA formateado
// ("$12,345.67"); nunca al revés, por eso no hace falta leer dígitos de
// vuelta del texto visible. Un segundo WeakMap marca si el control está
// "en edición" (true desde el primer dígito nuevo tecleado) para saber
// cuándo hay que descartar el valor anterior vs. seguir agregando al
// que ya se está construyendo.

import type { FormControl } from '@angular/forms';

const digitosPorControl = new WeakMap<object, string>();
const editandoPorControl = new WeakMap<object, boolean>();

/** Convierte un string de puros dígitos (centavos) a "$12,345.67". */
function formatearDesdeDigitos(digitos: string): string {
  const limpio = digitos.replace(/^0+(?=\d)/, ''); // sin ceros a la izquierda sobrantes
  const digitosCompletos = limpio.padStart(3, '0'); // asegura al menos "0.00"
  const centavos = digitosCompletos.slice(-2);
  const entero = digitosCompletos.slice(0, -2) || '0';
  const enteroConComas = Number(entero).toLocaleString('en-US');
  return `$${enteroConComas}.${centavos}`;
}

/** Convierte un número (ej. el monto que ya trae la transacción al abrir el modal) al string de dígitos en centavos que usa este helper internamente. */
function numeroADigitos(valor: number | null | undefined): string {
  if (!valor || !Number.isFinite(valor) || valor <= 0) {
    return '';
  }
  // Redondea a centavos y quita el punto: 1234.5 -> "123450" -> interpretado como 1234.50
  const centavosTotales = Math.round(valor * 100);
  return String(centavosTotales);
}

/**
 * Inicializa (o reinicializa) el valor formateado de un control a partir
 * de un número, y registra sus dígitos internos para que el
 * type-to-replace funcione correctamente desde el primer teclazo del
 * usuario. Llamar una vez al construir el formulario, al precargar
 * datos de edición, o al crear una fila nueva en blanco (pasando null).
 */
export function inicializarMontoControl(
  control: FormControl<string>,
  valor: number | null | undefined
): void {
  const digitos = numeroADigitos(valor);
  digitosPorControl.set(control, digitos);
  editandoPorControl.set(control, false);
  control.setValue(digitos ? formatearDesdeDigitos(digitos) : '', { emitEvent: false });
}

/**
 * Handler único para (keydown) en el input de monto. Implementa
 * type-to-replace: el primer dígito que se escribe después de que el
 * campo "ya tenía" un valor (recién inicializado, o tras la última
 * edición confirmada) descarta todo lo anterior y empieza un número
 * nuevo desde cero; los dígitos siguientes se agregan a la derecha.
 * Backspace borra el último dígito capturado. Cualquier otra tecla
 * (Tab, flechas, Shift, etc.) se deja pasar sin tocar nada.
 */
export function manejarTecleoMonto(
  control: FormControl<string>,
  evento: KeyboardEvent
): void {
  const tecla = evento.key;
  const esDigito = /^[0-9]$/.test(tecla);
  const esBackspace = tecla === 'Backspace';

  if (!esDigito && !esBackspace) {
    return;
  }

  evento.preventDefault();

  const editando = editandoPorControl.get(control) ?? false;
  let digitosActuales = digitosPorControl.get(control) ?? '';

  if (esDigito) {
    if (!editando) {
      digitosActuales = '';
    }
    digitosActuales = digitosActuales + tecla;
  } else {
    digitosActuales = digitosActuales.slice(0, -1);
  }

  editandoPorControl.set(control, true);
  digitosPorControl.set(control, digitosActuales);
  control.setValue(digitosActuales ? formatearDesdeDigitos(digitosActuales) : '', { emitEvent: true });
}

/** Devuelve el monto numérico real (en pesos, con 2 decimales) listo para mandar al backend. */
export function montoControlANumero(control: FormControl<string>): number {
  const digitos = digitosPorControl.get(control);
  if (digitos === undefined) {
    // Respaldo por si el control nunca pasó por este helper (no debería
    // pasar si se usó inicializarMontoControl, pero evita un NaN silencioso).
    const limpio = control.value.replace(/[$,]/g, '');
    return Number(limpio) || 0;
  }
  const digitosCompletos = digitos.padStart(3, '0');
  const centavos = digitosCompletos.slice(-2);
  const entero = digitosCompletos.slice(0, -2) || '0';
  return Number(`${entero}.${centavos}`);
}
