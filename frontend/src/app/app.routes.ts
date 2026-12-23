// ============================================================
// REEMPLAZA: src/app/app.routes.ts
// Cambios: se agregaron las rutas 'transacciones-admin' y
// 'transacciones-aprobador' (líneas nuevas marcadas abajo), todo lo
// demás queda exactamente igual al archivo que adjuntaste.
// ============================================================

import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth-guard';
import { rolGuard } from './core/guards/rol-guard';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./features/auth/login/login').then(m => m.Login) },
  { path: 'recuperar-contrasena', loadComponent: () => import('./features/auth/recuperar-contrasena/recuperar-contrasena').then(m => m.RecuperarContrasena) },
  {
    path: '',
    loadComponent: () => import('./shared/layout/layout').then(m => m.Layout),
    canActivate: [authGuard],
    children: [
      { path: 'inicio', loadComponent: () => import('./features/home/home').then(m => m.Home) },
      { path: 'mi-transaccion', loadComponent: () => import('./features/transacciones/mi-transaccion/mi-transaccion').then(m => m.MiTransaccion) },
      // NUEVO: pantalla de Administrador/Finanzas para gestionar todas las transacciones.
      { path: 'transacciones-admin', loadComponent: () => import('./features/transacciones/transacciones-admin/transacciones-admin').then(m => m.TransaccionesAdmin), canActivate: [rolGuard(['Administrador', 'Finanzas'])] },
      // NUEVO: pantalla de Aprobador (Coordinador/Ejecutivo) para aprobar/rechazar solicitudes.
      { path: 'transacciones-aprobador', loadComponent: () => import('./features/transacciones/transacciones-aprobador/transacciones-aprobador').then(m => m.TransaccionesAprobador), canActivate: [rolGuard(['Aprobador Coordinador', 'Aprobador Ejecutivo'])] },
      { path: 'usuarios', loadComponent: () => import('./features/usuarios/listado/listado').then(m => m.UsuariosListado), canActivate: [rolGuard(['Administrador'])] },
      { path: 'companias', loadComponent: () => import('./features/catalogos/companias/listado/listado').then(m => m.CompaniasListado), canActivate: [rolGuard(['Administrador'])] },
      { path: 'marcas', loadComponent: () => import('./features/catalogos/marcas/listado/listado').then(m => m.MarcasListado), canActivate: [rolGuard(['Administrador'])] },
      { path: 'proyectos', loadComponent: () => import('./features/catalogos/proyectos/listado/listado').then(m => m.ProyectosListado), canActivate: [rolGuard(['Administrador'])] },
      { path: 'bancos', loadComponent: () => import('./features/catalogos/bancos/listado/listado').then(m => m.BancosListado), canActivate: [rolGuard(['Administrador'])] },
      { path: 'roles', loadComponent: () => import('./features/catalogos/roles/listado/listado').then(m => m.RolesListado), canActivate: [rolGuard(['Administrador'])] },
      { path: 'tipos-de-gasto', loadComponent: () => import('./features/catalogos/tipos-de-gasto/listado/listado').then(m => m.TiposDeGastoListado), canActivate: [rolGuard(['Administrador'])] },
      { path: 'catalogo-productos-sat', loadComponent: () => import('./features/catalogos/catalogo-productos-sat/listado/listado').then(m => m.CatalogoProductosSATListado), canActivate: [rolGuard(['Administrador'])] },
      { path: 'catalogo-gasto-trabajador', loadComponent: () => import('./features/catalogos/catalogo-gasto-trabajador/listado/listado').then(m => m.CatalogoGastoTrabajadorListado), canActivate: [rolGuard(['Administrador'])] },
      { path: 'centros-costo', loadComponent: () => import('./features/catalogos/centros-costo/listado/listado').then(m => m.CentrosCostoListado), canActivate: [rolGuard(['Administrador'])] }
    ]
  },
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  { path: '**', redirectTo: 'login' }
];
