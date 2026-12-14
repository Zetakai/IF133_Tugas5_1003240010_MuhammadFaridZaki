import { Component, OnInit, inject, signal } from '@angular/core';
import { toApiError } from '../../core/api-error';
import { UserService } from '../../core/api.services';
import { TanggalPipe } from '../../core/format';
import { User } from '../../core/models';

// daftar pengguna, khusus Admin (dijaga adminGuard di frontend dan [Authorize(Roles = "Admin")] di backend)
@Component({
  selector: 'app-user-list',
  imports: [TanggalPipe],
  templateUrl: './user-list.html',
})
export class UserListPage implements OnInit {
  private readonly service = inject(UserService);

  protected readonly users = signal<User[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.service.getAll().subscribe({
      next: (list) => {
        this.users.set(list);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(toApiError(err).message);
        this.loading.set(false);
      },
    });
  }
}
