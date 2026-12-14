import { Component, OnInit, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { toApiError } from '../../core/api-error';
import { CategoryService } from '../../core/api.services';
import { AuthService } from '../../core/auth.service';
import { Category } from '../../core/models';
import { NoticeService } from '../../core/notice.service';

// halaman kategori: lihat, tambah, ganti nama, hapus (hapus cuma Admin)
@Component({
  selector: 'app-category-list',
  imports: [ReactiveFormsModule],
  templateUrl: './category-list.html',
})
export class CategoryListPage implements OnInit {
  private readonly service = inject(CategoryService);
  private readonly notice = inject(NoticeService);
  protected readonly auth = inject(AuthService);

  protected readonly categories = signal<Category[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly addError = signal<string | null>(null);
  protected readonly editError = signal<string | null>(null);
  protected readonly editingId = signal<number | null>(null);
  protected readonly confirmId = signal<number | null>(null);

  // aturan nama sama dengan CreateCategoryDto: wajib, 3-50 karakter
  private readonly nameRules = [Validators.required, Validators.minLength(3), Validators.maxLength(50)];
  protected readonly newName = new FormControl('', { nonNullable: true, validators: this.nameRules });
  protected readonly editName = new FormControl('', { nonNullable: true, validators: this.nameRules });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.service.getAll().subscribe({
      next: (list) => {
        this.categories.set(list);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(toApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  add(): void {
    if (this.newName.invalid) {
      this.newName.markAsTouched();
      this.addError.set('Nama kategori wajib diisi, 3-50 karakter.');
      return;
    }

    this.addError.set(null);
    this.service.create(this.newName.value).subscribe({
      next: (created) => {
        this.categories.update((list) => [...list, created]);
        this.newName.reset();
        this.notice.show(`Kategori "${created.name}" ditambahkan.`, 'success');
      },
      // misal 409 kalau namanya udah dipakai
      error: (err) => this.addError.set(firstMessage(err)),
    });
  }

  startEdit(category: Category): void {
    this.editingId.set(category.id);
    this.editError.set(null);
    this.editName.setValue(category.name);
  }

  saveEdit(category: Category): void {
    if (this.editName.invalid) {
      this.editError.set('Nama kategori wajib diisi, 3-50 karakter.');
      return;
    }

    const name = this.editName.value.trim();
    this.service.update(category.id, name).subscribe({
      next: () => {
        this.categories.update((list) => list.map((c) => (c.id === category.id ? { ...c, name } : c)));
        this.editingId.set(null);
        this.notice.show('Nama kategori disimpan.', 'success');
      },
      error: (err) => this.editError.set(firstMessage(err)),
    });
  }

  remove(category: Category): void {
    this.service.delete(category.id).subscribe({
      next: () => {
        this.categories.update((list) => list.filter((c) => c.id !== category.id));
        this.confirmId.set(null);
        this.notice.show(`Kategori "${category.name}" dihapus. Produknya sekarang tanpa kategori.`, 'success');
      },
      error: (err) => {
        this.confirmId.set(null);
        this.notice.show(firstMessage(err), 'error');
      },
    });
  }
}

// ambil 1 pesan yang paling jelas dari error API
function firstMessage(err: unknown): string {
  const apiError = toApiError(err);
  const fieldMessage = Object.values(apiError.fieldErrors)[0]?.[0];
  return fieldMessage ?? apiError.message;
}
