import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthService } from './auth.service';
import { NoticeService } from './notice.service';

// tiap request ke API otomatis ditempel header Authorization: Bearer <token>
// kalau API balas 401 (token kedaluwarsa / ga valid), user dikeluarkan lalu diarahkan ke halaman login
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const notice = inject(NoticeService);

  // token cuma dikirim ke API kita sendiri, jangan ke domain lain
  const isOurApi = req.url.startsWith(environment.apiUrl);
  const token = auth.token();
  const request = token && isOurApi ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

  return next(request).pipe(
    catchError((err: unknown) => {
      const isLogin = req.url.endsWith('/auth/login');
      if (err instanceof HttpErrorResponse && err.status === 401 && token && isOurApi && !isLogin) {
        auth.logout();
        notice.show('Sesi kamu sudah habis, silakan login lagi.', 'error');
        router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
      }
      return throwError(() => err);
    }),
  );
};
