import { HttpErrorResponse } from '@angular/common/http';
import { environment } from '../../environments/environment';
import { ProblemDetails } from './models';

// error dari API yang udah dirapikan biar gampang ditampilkan di halaman
export interface ApiError {
  status: number;
  message: string;
  // error per field, key-nya huruf kecil semua ("Name" -> "name") biar gampang dicocokkan ke form
  fieldErrors: Record<string, string[]>;
  traceId?: string;
}

export function toApiError(err: unknown): ApiError {
  if (!(err instanceof HttpErrorResponse)) {
    return { status: -1, message: 'Terjadi kesalahan tak terduga di aplikasi.', fieldErrors: {} };
  }

  // status 0 = request ga nyampe ke server (backend mati, salah alamat, atau diblokir CORS)
  if (err.status === 0) {
    return {
      status: 0,
      message: `Backend tidak bisa dihubungi. Pastikan API sudah jalan di ${environment.apiUrl}.`,
      fieldErrors: {},
    };
  }

  const body = (typeof err.error === 'object' ? err.error : null) as ProblemDetails | null;

  const fieldErrors: Record<string, string[]> = {};
  for (const [key, messages] of Object.entries(body?.errors ?? {})) {
    fieldErrors[key.toLowerCase()] = messages;
  }

  return {
    status: err.status,
    message: body?.detail ?? body?.title ?? `Request gagal (HTTP ${err.status}).`,
    fieldErrors,
    traceId: body?.traceId,
  };
}
