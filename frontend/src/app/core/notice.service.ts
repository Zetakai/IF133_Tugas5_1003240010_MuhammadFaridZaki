import { Injectable, signal } from '@angular/core';

export type NoticeKind = 'success' | 'error' | 'info';

export interface Notice {
  text: string;
  kind: NoticeKind;
}

// pesan singkat di pojok layar (berhasil simpan, gagal hapus, dll)
@Injectable({ providedIn: 'root' })
export class NoticeService {
  readonly current = signal<Notice | null>(null);

  private timer: ReturnType<typeof setTimeout> | undefined;

  show(text: string, kind: NoticeKind = 'info'): void {
    this.current.set({ text, kind });

    // hilang sendiri setelah 4 detik
    clearTimeout(this.timer);
    this.timer = setTimeout(() => this.current.set(null), 4000);
  }

  close(): void {
    clearTimeout(this.timer);
    this.current.set(null);
  }
}
