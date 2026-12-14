import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environments/environment';
import { ProductService } from './api.services';

describe('ProductService', () => {
  let service: ProductService;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(ProductService);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('getAll mengirim search dan categoryId sebagai query string', () => {
    service.getAll({ search: '  mouse ', categoryId: 3 }).subscribe();

    const req = backend.expectOne((r) => r.url === `${environment.apiUrl}/products`);
    expect(req.request.params.get('search')).toBe('mouse');
    expect(req.request.params.get('categoryId')).toBe('3');
    req.flush([]);
  });

  it('getAll tanpa filter tidak mengirim query string', () => {
    service.getAll().subscribe();

    const req = backend.expectOne(`${environment.apiUrl}/products`);
    expect(req.request.params.keys()).toEqual([]);
    req.flush([]);
  });

  it('update memakai PUT dan delete memakai DELETE ke /products/{id}', () => {
    const input = { name: 'Mouse', description: null, price: 1000, stock: 1, categoryId: null };
    service.update(7, input).subscribe();
    service.delete(7).subscribe();

    const put = backend.expectOne({ method: 'PUT', url: `${environment.apiUrl}/products/7` });
    expect(put.request.body).toEqual(input);
    put.flush(null);
    backend.expectOne({ method: 'DELETE', url: `${environment.apiUrl}/products/7` }).flush(null);
  });
});
