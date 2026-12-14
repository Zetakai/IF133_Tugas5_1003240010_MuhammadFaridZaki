import { Pipe, PipeTransform } from '@angular/core';

// format angka dan tanggal ala Indonesia

const rupiahFormat = new Intl.NumberFormat('id-ID', {
  style: 'currency',
  currency: 'IDR',
  maximumFractionDigits: 0,
});

const dateFormat = new Intl.DateTimeFormat('id-ID', {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
});

// 150000 -> "Rp 150.000"
@Pipe({ name: 'rupiah' })
export class RupiahPipe implements PipeTransform {
  transform(value: number | null | undefined): string {
    return value == null ? '-' : rupiahFormat.format(value);
  }
}

// "2026-12-14T10:00:00Z" -> "14 Des 2026, 17.00" (jam lokal)
@Pipe({ name: 'tanggal' })
export class TanggalPipe implements PipeTransform {
  transform(value: string | null | undefined): string {
    return value ? dateFormat.format(new Date(value)) : '-';
  }
}
