// ============================================================
// REEMPLAZA el archivo existente en:
// src/app/core/models/usuario.models.ts
// ============================================================
// Cambios de esta entrega (1 dic 2026):
// - Se elimina presupuestoMensual de todas las interfaces.
// - Se eliminan companiaId y marcaId de los payloads de Crear/Actualizar
//   (ya no se envían al backend; solo proyectoId).
// - Usuario y UsuarioDetalle SÍ conservan compania/marca/marcaId (y
//   UsuarioDetalle conserva companiaId) como campos de solo lectura:
//   el backend los sigue devolviendo, derivados de Proyecto -> Marca ->
//   Compañía, para no romper el listado ni el detalle.
// ============================================================

export interface Usuario {
  id: number;
  nombreCompleto: string;
  correoCorporativo: string;
  rol: string;
  compania: string;
  marcaId: number;
  marca: string;
  proyecto: string;
  centroCostoId: number | null;
  cuotaIndividual: number | null; // <-- (opcional, por si luego se muestra)
  activo: boolean;
  fechaCreacion: string;
}

export interface UsuarioDetalle {
  id: number;
  nombreCompleto: string;
  correoCorporativo: string;
  rolId: number;
  rol: string;
  companiaId: number;
  compania: string;
  marcaId: number;
  marca: string;
  proyectoId: number;
  proyecto: string;
  bancoId: number;
  numeroCuenta: string;
  clabeInterbancaria: string;
  numeroTarjeta: string;
  activo: boolean;
  jobCandidateId: number | null;
  fechaCreacion: string;
}

export interface CrearUsuarioPayload {
  nombreCompleto: string;
  correoCorporativo: string;
  password: string;
  rolId: number;
  proyectoId: number;
  bancoId: number;
  numeroCuenta: string;
  clabeInterbancaria: string;
  numeroTarjeta: string;
  jobCandidateId: number | null;
}

export interface ActualizarUsuarioPayload {
  nombreCompleto: string;
  correoCorporativo: string;
  rolId: number;
  proyectoId: number;
  bancoId: number;
  numeroCuenta: string;
  clabeInterbancaria: string;
  numeroTarjeta: string;
  jobCandidateId: number | null;
}

/** Enmascara un número de tarjeta dejando visibles solo los últimos 4 dígitos, ej. '•••• •••• •••• 1234'. */
export function enmascararTarjeta(numeroTarjeta: string | null | undefined): string {
  if (!numeroTarjeta || numeroTarjeta.length < 4) {
    return '';
  }
  const ultimos4 = numeroTarjeta.slice(-4);
  return `•••• •••• •••• ${ultimos4}`;
}
