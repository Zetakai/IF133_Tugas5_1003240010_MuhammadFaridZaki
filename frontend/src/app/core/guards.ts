import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { NoticeService } from './notice.service';

// halaman yang butuh login (tambah/ubah produk)
// ini cuma buat kenyamanan di UI, penjaga yang beneran tetap di backend ([Authorize])
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.hasValidSession()) {
    return true;
  }

  inject(NoticeService).show('Login dulu untuk membuka halaman ini.', 'info');
  return router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};

// halaman khusus Admin (daftar pengguna)
export const adminGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const notice = inject(NoticeService);

  if (!auth.hasValidSession()) {
    notice.show('Login dulu untuk membuka halaman ini.', 'info');
    return router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
  }

  if (auth.isAdmin()) {
    return true;
  }

  notice.show('Halaman ini khusus Admin. Akun kamu role User.', 'error');
  return router.createUrlTree(['/produk']);
};
