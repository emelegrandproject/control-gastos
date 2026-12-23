import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth';

export function rolGuard(rolesPermitidos: string[]): CanActivateFn {
  return () => {
    const authService = inject(AuthService);
    const router = inject(Router);

    const usuario = authService.usuario();
    if (usuario && rolesPermitidos.includes(usuario.rol)) {
      return true;
    }

    router.navigateByUrl(usuario ? '/inicio' : '/login');
    return false;
  };
}