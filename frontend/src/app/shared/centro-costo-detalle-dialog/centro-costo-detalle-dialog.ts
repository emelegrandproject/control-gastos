// ============================================================
// ARCHIVO NUEVO — crear en:
// src/app/shared/centro-costo-detalle-dialog/centro-costo-detalle-dialog.ts
// (mismo patrón que usuario-detalle-dialog.ts)
// ============================================================

import { Component, OnInit, inject, signal } from '@angular/core';
import { DecimalPipe, DatePipe } from '@angular/common';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { CatalogosService } from '../../core/services/catalogos';
import { CentroCostoAdmin } from '../../core/models/catalogo.models';

export interface CentroCostoDetalleDialogData {
  centroCostoId: number;
}

@Component({
  selector: 'app-centro-costo-detalle-dialog',
  imports: [DecimalPipe, DatePipe, MatProgressSpinnerModule],
  templateUrl: './centro-costo-detalle-dialog.html',
  styleUrl: './centro-costo-detalle-dialog.scss'
})
export class CentroCostoDetalleDialog implements OnInit {
  private readonly catalogosService = inject(CatalogosService);
  protected readonly data = inject<CentroCostoDetalleDialogData>(MAT_DIALOG_DATA);

  protected readonly centro = signal<CentroCostoAdmin | null>(null);
  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);

  ngOnInit(): void {
    this.catalogosService.listarCentrosCostoAdmin().subscribe({
      next: (centros) => {
        const centro = centros.find((c) => c.id === this.data.centroCostoId);
        if (!centro) {
          this.errorMensaje.set('No se encontró el centro de costo.');
          this.cargando.set(false);
          return;
        }
        this.centro.set(centro);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar la información del centro de costo.');
        this.cargando.set(false);
      }
    });
  }

  protected sumaCuotas(centro: CentroCostoAdmin): number {
    return centro.usuariosAsignados.reduce((acc, a) => acc + a.cuotaIndividual, 0);
  }
}
