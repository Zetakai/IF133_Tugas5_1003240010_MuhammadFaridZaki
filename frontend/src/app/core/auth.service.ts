import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { Role, TokenResponse, User } from './models';

// data login yang disimpan di localStorage
interface Session {
  accessToken: string;
  expiresAt: string;
  username: string;
  role: Role;
}

export const SESSION_KEY = 'inventoko.session';

// urusan login, logout, dan siapa yang lagi login
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly session = signal<Session | null>(readSession());

  // dipakai di template: nama user, role, dan status login
  readonly user = computed(() => {
    const s = this.session();
    return s ? { username: s.username, role: s.role } : null;
  });
  readonly isLoggedIn = computed(() => this.session() !== null);
  readonly isAdmin = computed(() => this.session()?.role === 'Admin');

  login(username: string, password: string): Observable<TokenResponse> {
    return this.http
      .post<TokenResponse>(`${environment.apiUrl}/auth/login`, { username, password })
      .pipe(tap((res) => this.saveSession(res)));
  }

  register(username: string, password: string): Observable<User> {
    return this.http.post<User>(`${environment.apiUrl}/auth/register`, { username, password });
  }

  logout(): void {
    localStorage.removeItem(SESSION_KEY);
    this.session.set(null);
  }

  token(): string | null {
    return this.session()?.accessToken ?? null;
  }

  // dicek tiap pindah halaman, karena token bisa kedaluwarsa waktu aplikasi masih kebuka
  hasValidSession(): boolean {
    const s = this.session();
    if (s && isExpired(s)) {
      this.logout();
      return false;
    }
    return s !== null;
  }

  private saveSession(res: TokenResponse): void {
    const session: Session = {
      accessToken: res.accessToken,
      expiresAt: res.expiresAt,
      username: res.username,
      role: res.role,
    };
    localStorage.setItem(SESSION_KEY, JSON.stringify(session));
    this.session.set(session);
  }
}

function isExpired(session: Session): boolean {
  return new Date(session.expiresAt).getTime() <= Date.now();
}

// ambil sesi lama waktu halaman di-refresh, yang udah kedaluwarsa dibuang
function readSession(): Session | null {
  try {
    const raw = localStorage.getItem(SESSION_KEY);
    if (!raw) {
      return null;
    }
    const session = JSON.parse(raw) as Session;
    if (isExpired(session)) {
      localStorage.removeItem(SESSION_KEY);
      return null;
    }
    return session;
  } catch {
    localStorage.removeItem(SESSION_KEY);
    return null;
  }
}
