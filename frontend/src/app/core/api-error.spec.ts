import { HttpErrorResponse } from '@angular/common/http';
import { toApiError } from './api-error';

describe('toApiError', () => {
  it('error validasi 400 dipecah per field dengan key huruf kecil', () => {
    const err = new HttpErrorResponse({
      status: 400,
      error: {
        title: 'Data yang dikirim tidak valid.',
        errors: { Name: ['Name wajib diisi.'], CategoryId: ['Category dengan id 9 tidak ditemukan.'] },
        traceId: 'abc',
      },
    });

    const result = toApiError(err);

    expect(result.status).toBe(400);
    expect(result.message).toBe('Data yang dikirim tidak valid.');
    expect(result.fieldErrors['name']).toEqual(['Name wajib diisi.']);
    expect(result.fieldErrors['categoryid']).toEqual(['Category dengan id 9 tidak ditemukan.']);
    expect(result.traceId).toBe('abc');
  });

  it('detail lebih diutamakan daripada title', () => {
    const err = new HttpErrorResponse({
      status: 403,
      error: { title: 'Akses ditolak.', detail: 'Role kamu tidak punya izin untuk aksi ini.' },
    });

    expect(toApiError(err).message).toBe('Role kamu tidak punya izin untuk aksi ini.');
  });

  it('status 0 artinya backend tidak bisa dihubungi', () => {
    const err = new HttpErrorResponse({ status: 0 });

    expect(toApiError(err).message).toContain('Backend tidak bisa dihubungi');
  });
});
