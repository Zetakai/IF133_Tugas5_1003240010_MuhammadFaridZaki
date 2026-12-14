import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/guards';

// daftar halaman, komponennya baru di-load waktu halamannya dibuka (lazy load)
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'produk' },
  {
    path: 'login',
    title: 'Masuk · InvenToko',
    loadComponent: () => import('./pages/login/login').then((m) => m.LoginPage),
  },
  {
    path: 'daftar',
    title: 'Daftar · InvenToko',
    loadComponent: () => import('./pages/register/register').then((m) => m.RegisterPage),
  },
  {
    path: 'produk',
    title: 'Produk · InvenToko',
    loadComponent: () => import('./pages/products/product-list').then((m) => m.ProductListPage),
  },
  {
    path: 'produk/baru',
    title: 'Tambah Produk · InvenToko',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/products/product-form').then((m) => m.ProductFormPage),
  },
  {
    path: 'produk/:id/ubah',
    title: 'Ubah Produk · InvenToko',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/products/product-form').then((m) => m.ProductFormPage),
  },
  {
    path: 'kategori',
    title: 'Kategori · InvenToko',
    loadComponent: () => import('./pages/categories/category-list').then((m) => m.CategoryListPage),
  },
  {
    path: 'pengguna',
    title: 'Pengguna · InvenToko',
    canActivate: [adminGuard],
    loadComponent: () => import('./pages/users/user-list').then((m) => m.UserListPage),
  },
  // alamat yang ga dikenal dibalikin ke daftar produk
  { path: '**', redirectTo: 'produk' },
];
