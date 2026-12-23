// ============================================================
// REEMPLAZA: src/app/features/usuarios/listado/listado.ts
// ============================================================
//
// Cambios de esta entrega (25 nov 2026):
// - Se agrega el mismo offcanvas lateral tipo Mendel que ya tienen
//   mi-transaccion y transacciones-admin (mat-sidenav modo "side", sin
//   backdrop: la tabla sigue viva/manipulable con el panel abierto,
//   botón de expandir a pantalla completa y botón de cerrar).
// - Las 3 acciones que antes abrían un MatDialog (Ver detalle, Editar,
//   + Nuevo usuario) ahora abren ese mismo panel lateral, cada una en
//   un "sub-modo" distinto (panelModo: 'detalle' | 'editar' | 'alta'):
//     - 'detalle' → <app-usuario-detalle> (solo lectura, con logo del banco)
//     - 'editar'  → <app-usuario-formulario modo="edicion">
//     - 'alta'    → <app-usuario-formulario modo="alta">
// - Los MatDialog (UsuarioDetalleDialog/UsuarioEditarDialog/UsuarioAltaDialog)
//   ya NO se usan desde esta pantalla y se pueden dejar de importar, pero
//   no se eliminan sus archivos por si algo más los usa.
// - Todo lo demás (buscador, tabla, toggle activar/desactivar, paginador)
//   se conserva exactamente igual a la entrega anterior.

import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatAutocompleteModule } from '@angular/material/autocomplete';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatSidenavModule } from '@angular/material/sidenav';
import { UsuariosService } from '../../../core/services/usuarios';
import { Usuario } from '../../../core/models/usuario.models';
import { ConfirmDialog, ConfirmDialogData } from '../../../shared/confirm-dialog/confirm-dialog';
import { UsuarioDetalle } from '../../../shared/usuario-detalle/usuario-detalle';
import { UsuarioFormulario } from '../../../shared/usuario-formulario/usuario-formulario';

type PanelModo = 'detalle' | 'editar' | 'alta' | null;

@Component({
  selector: 'app-usuarios-listado',
  imports: [
    ReactiveFormsModule,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatButtonModule,
    MatProgressSpinnerModule,
    MatFormFieldModule,
    MatInputModule,
    MatAutocompleteModule,
    MatDialogModule,
    MatIconModule,
    MatTooltipModule,
    MatSlideToggleModule,
    MatSidenavModule,
    UsuarioDetalle,
    UsuarioFormulario
  ],
  templateUrl: './listado.html',
  styleUrl: './listado.scss'
})
export class UsuariosListado implements OnInit {
  private readonly usuariosService = inject(UsuariosService);
  private readonly dialog = inject(MatDialog);

  protected readonly columnas = ['nombreCompleto', 'correoCorporativo', 'rol', 'activo', 'acciones'];
  protected readonly usuarios = signal<Usuario[]>([]);
  protected readonly cargando = signal(true);
  protected readonly errorMensaje = signal<string | null>(null);
  protected readonly orden = signal<Sort>({ active: '', direction: '' });

  protected readonly paginaActual = signal(0);
  protected readonly tamanoPagina = 21;

  protected readonly busquedaControl = new FormControl('', { nonNullable: true });
  private readonly busqueda = toSignal(this.busquedaControl.valueChanges, { initialValue: '' });

  protected readonly sugerencias = computed(() => {
    const texto = this.busqueda().trim().toLowerCase();
    if (!texto) {
      return [];
    }
    return this.usuarios()
      .filter((usuario) =>
        usuario.nombreCompleto.toLowerCase().includes(texto) ||
        usuario.correoCorporativo.toLowerCase().includes(texto)
      )
      .slice(0, 8);
  });

  private readonly usuariosFiltrados = computed(() => {
    const texto = this.busqueda().trim().toLowerCase();
    if (!texto) {
      return this.usuarios();
    }
    return this.usuarios().filter((usuario) =>
      usuario.nombreCompleto.toLowerCase().includes(texto) ||
      usuario.correoCorporativo.toLowerCase().includes(texto)
    );
  });

  protected readonly usuariosOrdenados = computed(() => {
    const { active, direction } = this.orden();
    const lista = [...this.usuariosFiltrados()];
    if (!active || !direction) {
      return lista;
    }
    const factor = direction === 'asc' ? 1 : -1;
    return lista.sort((a, b) => {
      const valorA = a[active as keyof Usuario];
      const valorB = b[active as keyof Usuario];
      if (valorA == null || valorB == null) {
        return 0;
      }
      if (typeof valorA === 'number' && typeof valorB === 'number') {
        return (valorA - valorB) * factor;
      }
      if (typeof valorA === 'boolean' && typeof valorB === 'boolean') {
        return (valorA === valorB ? 0 : valorA ? 1 : -1) * factor;
      }
      return String(valorA).localeCompare(String(valorB)) * factor;
    });
  });

  protected readonly usuariosPaginados = computed(() => {
    const inicio = this.paginaActual() * this.tamanoPagina;
    return this.usuariosOrdenados().slice(inicio, inicio + this.tamanoPagina);
  });

  // ===== Offcanvas lateral (mode="side", igual que mi-transaccion y
  // transacciones-admin): la tabla sigue viva/manipulable con el panel
  // abierto. panelModo decide qué contenido se muestra adentro. =====
  protected readonly offcanvasAbierto = signal(false);
  protected readonly panelExpandido = signal(false);
  protected readonly panelModo = signal<PanelModo>(null);
  protected readonly usuarioSeleccionadoId = signal<number | null>(null);

  protected readonly tituloPanel = computed(() => {
    switch (this.panelModo()) {
      case 'detalle': return 'Detalle de usuario';
      case 'editar': return 'Editar usuario';
      case 'alta': return 'Nuevo usuario';
      default: return '';
    }
  });

  ngOnInit(): void {
    this.cargarUsuarios();
    this.busquedaControl.valueChanges.subscribe(() => this.paginaActual.set(0));
  }

  protected cargarUsuarios(): void {
    this.cargando.set(true);
    this.errorMensaje.set(null);

    this.usuariosService.listar().subscribe({
      next: (usuarios) => {
        this.usuarios.set(usuarios);
        this.cargando.set(false);
      },
      error: () => {
        this.errorMensaje.set('No se pudo cargar el listado de usuarios.');
        this.cargando.set(false);
      }
    });
  }

  protected nuevoUsuario(): void {
    this.panelModo.set('alta');
    this.usuarioSeleccionadoId.set(null);
    this.panelExpandido.set(false);
    this.offcanvasAbierto.set(true);
  }

  protected verDetalle(usuario: Usuario): void {
    this.panelModo.set('detalle');
    this.usuarioSeleccionadoId.set(usuario.id);
    this.panelExpandido.set(false);
    this.offcanvasAbierto.set(true);
  }

  protected editarUsuario(usuario: Usuario): void {
    this.panelModo.set('editar');
    this.usuarioSeleccionadoId.set(usuario.id);
    this.panelExpandido.set(false);
    this.offcanvasAbierto.set(true);
  }

  protected cerrarOffcanvas(): void {
    this.offcanvasAbierto.set(false);
    this.panelExpandido.set(false);
    this.panelModo.set(null);
    this.usuarioSeleccionadoId.set(null);
  }

  protected alternarExpandido(): void {
    this.panelExpandido.update((v) => !v);
  }

  // Llamado por app-usuario-formulario cuando guarda con éxito (alta o
  // edición): recarga el listado y cierra el panel.
  protected onFormularioGuardado(): void {
    this.cargarUsuarios();
    this.cerrarOffcanvas();
  }

  protected ordenarPor(sort: Sort): void {
    this.orden.set(sort);
    this.paginaActual.set(0);
  }

  protected cambiarPagina(evento: PageEvent): void {
    this.paginaActual.set(evento.pageIndex);
  }

  protected cambiarEstado(usuario: Usuario, nuevoValor: boolean): void {
    if (!nuevoValor) {
      const dialogRef = this.dialog.open(ConfirmDialog, {
        width: '420px',
        data: {
          titulo: 'Desactivar usuario',
          mensaje: `¿Seguro que quieres desactivar a ${usuario.nombreCompleto}? No podrá iniciar sesión mientras esté inactivo.`,
          textoConfirmar: 'Desactivar'
        } satisfies ConfirmDialogData
      });

      dialogRef.afterClosed().subscribe((confirmado) => {
        if (confirmado) {
          this.aplicarCambioEstado(usuario, false);
        }
      });
      return;
    }

    this.aplicarCambioEstado(usuario, true);
  }

  private aplicarCambioEstado(usuario: Usuario, nuevoValor: boolean): void {
    const accion = nuevoValor ? this.usuariosService.activar(usuario.id) : this.usuariosService.desactivar(usuario.id);

    accion.subscribe({
      next: () => {
        this.usuarios.update((lista) =>
          lista.map((u) => (u.id === usuario.id ? { ...u, activo: nuevoValor } : u))
        );
      },
      error: () => {
        this.errorMensaje.set(`No se pudo cambiar el estado de ${usuario.nombreCompleto}.`);
      }
    });
  }

  obtenerIniciales(nombre: string): string {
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
