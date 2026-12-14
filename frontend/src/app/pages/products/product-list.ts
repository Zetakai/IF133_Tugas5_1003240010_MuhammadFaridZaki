import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { toApiError } from '../../core/api-error';
import { CategoryService, ProductService } from '../../core/api.services';
import { AuthService } from '../../core/auth.service';
import { RupiahPipe, TanggalPipe } from '../../core/format';
import { Category, Product } from '../../core/models';
import { NoticeService } from '../../core/notice.service';

// batas stok yang dianggap "menipis"
export const LOW_STOCK = 5;

// halaman utama: daftar produk + cari + filter kategori + hapus
@Component({
  selector: 'app-product-list',
  imports: [ReactiveFormsModule, RouterLink, RupiahPipe, TanggalPipe],
  templateUrl: './product-list.html',
})
export class ProductListPage implements OnInit {
  private readonly products$ = inject(ProductService);
  private readonly categories$ = inject(CategoryService);
  private readonly notice = inject(NoticeService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);
  protected readonly lowStock = LOW_STOCK;

  protected readonly products = signal<Product[]>([]);
  protected readonly categories = signal<Category[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  // id produk yang lagi ditanya "yakin hapus?"
  protected readonly confirmId = signal<number | null>(null);
  protected readonly deletingId = signal<number | null>(null);

  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly categoryId = new FormControl<number | null>(null);

  // ringkasan di atas tabel, dihitung ulang otomatis tiap data berubah
  protected readonly summary = computed(() => {
    const list = this.products();
    return {
      count: list.length,
      totalStock: list.reduce((sum, p) => sum + p.stock, 0),
      stockValue: list.reduce((sum, p) => sum + p.price * p.stock, 0),
      lowStock: list.filter((p) => p.stock < LOW_STOCK).length,
    };
  });

  ngOnInit(): void {
    this.categories$.getAll().subscribe({ next: (list) => this.categories.set(list) });
    this.load();

    // cari otomatis setelah user berhenti ngetik 300 ms
    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.load());
    this.categoryId.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.load());
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.products$.getAll({ search: this.search.value, categoryId: this.categoryId.value }).subscribe({
      next: (list) => {
        this.products.set(list);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(toApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  resetFilter(): void {
    this.search.setValue('', { emitEvent: false });
    this.categoryId.setValue(null, { emitEvent: false });
    this.load();
  }

  remove(product: Product): void {
    this.deletingId.set(product.id);
    this.products$.delete(product.id).subscribe({
      next: () => {
        // data di layar ikut dibuang tanpa reload, data di server udah kehapus
        this.products.update((list) => list.filter((p) => p.id !== product.id));
        this.confirmId.set(null);
        this.deletingId.set(null);
        this.notice.show(`Produk "${product.name}" dihapus.`, 'success');
      },
      error: (err) => {
        const apiError = toApiError(err);
        this.confirmId.set(null);
        this.deletingId.set(null);
        this.notice.show(`Gagal menghapus (${apiError.status}): ${apiError.message}`, 'error');
      },
    });
  }
}
