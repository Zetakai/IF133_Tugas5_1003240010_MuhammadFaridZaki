import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { environment } from '../environments/environment';
import { AuthService } from './core/auth.service';
import { NoticeService } from './core/notice.service';

// kerangka aplikasi: header + menu, pesan notifikasi, lalu isi halaman
@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
})
export class App {
  protected readonly auth = inject(AuthService);
  protected readonly notice = inject(NoticeService);
  protected readonly apiUrl = environment.apiUrl;
  private readonly router = inject(Router);

  logout(): void {
    this.auth.logout();
    this.notice.show('Kamu sudah keluar.', 'info');
    this.router.navigate(['/login']);
  }
}
