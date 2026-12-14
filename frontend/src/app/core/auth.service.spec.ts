import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environments/environment';
import { AuthService, SESSION_KEY } from './auth.service';

describe('AuthService', () => {
  let http: HttpTestingController;

  function setup(): AuthService {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    return TestBed.inject(AuthService);
  }

  beforeEach(() => localStorage.clear());
  afterEach(() => http.verify());

  it('login berhasil menyimpan token dan role', () => {
    const auth = setup();

    auth.login('admin', 'rahasia').subscribe();
    const req = http.expectOne(`${environment.apiUrl}/auth/login`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ username: 'admin', password: 'rahasia' });
    req.flush({
      accessToken: 'token-palsu',
      tokenType: 'Bearer',
      expiresAt: new Date(Date.now() + 60_000).toISOString(),
      username: 'admin',
      role: 'Admin',
    });

    expect(auth.isLoggedIn()).toBe(true);
    expect(auth.isAdmin()).toBe(true);
    expect(auth.token()).toBe('token-palsu');
    expect(localStorage.getItem(SESSION_KEY)).toContain('token-palsu');
  });

  it('logout menghapus sesi', () => {
    const auth = setup();
    auth.login('budi', 'rahasia').subscribe();
    http.expectOne(`${environment.apiUrl}/auth/login`).flush({
      accessToken: 't',
      tokenType: 'Bearer',
      expiresAt: new Date(Date.now() + 60_000).toISOString(),
      username: 'budi',
      role: 'User',
    });

    auth.logout();

    expect(auth.isLoggedIn()).toBe(false);
    expect(auth.token()).toBeNull();
    expect(localStorage.getItem(SESSION_KEY)).toBeNull();
  });

  it('sesi yang sudah kedaluwarsa tidak dipakai lagi waktu halaman dibuka', () => {
    localStorage.setItem(
      SESSION_KEY,
      JSON.stringify({ accessToken: 'lama', expiresAt: '2020-01-01T00:00:00Z', username: 'budi', role: 'User' }),
    );

    const auth = setup();

    expect(auth.isLoggedIn()).toBe(false);
    expect(localStorage.getItem(SESSION_KEY)).toBeNull();
  });
});
