import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { toApiError } from '../../core/api-error';
import { CategoryService, ProductService } from '../../core/api.services';
import { Category, ProductInput } from '../../core/models';
import { NoticeService } from '../../core/notice.service';

// satu form dipakai buat tambah (/produk/baru) dan ubah (/produk/:id/ubah)
@Component({
  selector: 'app-product-form',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './product-form.html',
})
export class ProductFormPage implements OnInit {
  private readonly productService = inject(ProductService);
  private readonly categoryService = inject(CategoryService);
  private readonly router = inject(Router);
  private readonly notice = inject(NoticeService);

  // diisi otomatis dari URL /produk/:id/ubah, kosong kalau tambah baru
  readonly id = input<string>();

  protected readonly categories = signal<Category[]>([]);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly notFound = signal(false);
  protected readonly error = signal<string | null>(null);
  // error per field dari backend (400), key huruf kecil
  protected readonly serverErrors = signal<Record<string, string[]>>({});

  // validasi di sini disamakan dengan CreateProductDto/UpdateProductDto di backend
  // tapi backend tetap ngecek ulang, karena request bisa aja dikirim tanpa lewat UI ini
  protected readonly form = inject(FormBuilder).group({
    name: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(100)]],
    description: ['', Validators.maxLength(250)],
    price: [null as number | null, [Validators.required, Validators.min(0), Validators.max(999_999_999)]],
    stock: [null as number | null, [Validators.required, Validators.min(0), Validators.max(1_000_000), Validators.pattern(/^\d+$/)]],
    categoryId: [null as number | null],
  });

  get isEdit(): boolean {
    return !!this.id();
  }

  ngOnInit(): void {
    this.categoryService.getAll().subscribe({ next: (list) => this.categories.set(list) });

    if (this.isEdit) {
      this.loading.set(true);
      this.productService.getById(Number(this.id())).subscribe({
        next: (p) => {
          this.form.patchValue({
            name: p.name,
            description: p.description ?? '',
            price: p.price,
            stock: p.stock,
            categoryId: p.categoryId,
          });
          this.loading.set(false);
        },
        error: (err) => {
          const apiError = toApiError(err);
          this.loading.set(false);
          if (apiError.status === 404) {
            this.notFound.set(true);
          } else {
            this.error.set(apiError.message);
          }
        },
      });
    }
  }

  // pesan error buat 1 field: error dari form dulu, kalau ga ada baru error dari server
  fieldError(field: 'name' | 'description' | 'price' | 'stock' | 'categoryId'): string | null {
    const control = this.form.controls[field];
    if (control.touched && control.errors) {
      const e = control.errors;
      if (e['required']) return 'Wajib diisi.';
      if (e['minlength']) return `Minimal ${e['minlength'].requiredLength} karakter.`;
      if (e['maxlength']) return `Maksimal ${e['maxlength'].requiredLength} karakter.`;
      if (e['min']) return `Tidak boleh kurang dari ${e['min'].min}.`;
      if (e['max']) return `Tidak boleh lebih dari ${e['max'].max.toLocaleString('id-ID')}.`;
      if (e['pattern']) return 'Harus bilangan bulat.';
    }
    return this.serverErrors()[field.toLowerCase()]?.join(' ') ?? null;
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const input: ProductInput = {
      name: value.name ?? '',
      description: value.description || null,
      price: value.price!,
      stock: value.stock!,
      categoryId: value.categoryId,
    };

    this.saving.set(true);
    this.error.set(null);
    this.serverErrors.set({});

    // tambah = POST, ubah = PUT. Hasilnya ga dipakai, cukup tahu berhasil/gagal
    const request: Observable<unknown> = this.isEdit
      ? this.productService.update(Number(this.id()), input)
      : this.productService.create(input);

    request.subscribe({
      next: () => {
        this.notice.show(this.isEdit ? `Produk "${input.name}" disimpan.` : `Produk "${input.name}" ditambahkan.`, 'success');
        this.router.navigate(['/produk']);
      },
      error: (err) => {
        const apiError = toApiError(err);
        this.saving.set(false);
        this.error.set(apiError.message);
        this.serverErrors.set(apiError.fieldErrors);
      },
    });
  }
}
