import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { SESSION_KEY } from './auth.service';
import { adminGuard, authGuard } from './guards';

function login(role: 'Admin' | 'User'): void {
  localStorage.setItem(
    SESSION_KEY,
    JSON.stringify({ accessToken: 't', expiresAt: new Date(Date.now() + 60_000).toISOString(), username: 'x', role }),
  );
}

function run(guard: typeof authGuard, url: string): boolean | UrlTree {
  TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient()] });
  return TestBed.runInInjectionContext(
    () => guard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot) as boolean | UrlTree,
  );
}

describe('guards', () => {
  beforeEach(() => localStorage.clear());

  it('authGuard: belum login diarahkan ke /login dengan returnUrl', () => {
    const result = run(authGuard, '/produk/baru');

    expect(result instanceof UrlTree).toBe(true);
    expect(result.toString()).toBe('/login?returnUrl=%2Fproduk%2Fbaru');
  });

  it('authGuard: sudah login boleh lewat', () => {
    login('User');

    expect(run(authGuard, '/produk/baru')).toBe(true);
  });

  it('adminGuard: role User ditolak dan dibalikin ke /produk', () => {
    login('User');

    const result = run(adminGuard, '/pengguna');

    expect(result.toString()).toBe('/produk');
  });

  it('adminGuard: role Admin boleh lewat', () => {
    login('Admin');

    expect(run(adminGuard, '/pengguna')).toBe(true);
  });
});
