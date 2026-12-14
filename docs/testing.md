# Testing InvenToko

Semua test di bawah lulus pada run terakhir. Output aslinya ada di folder [`evidence/`](evidence/):

| File | Isi |
|---|---|
| `01-backend-build-test.txt` | `dotnet build` + `dotnet test` (22 test) |
| `02-frontend-build-test.txt` | `ng build` production + `ng test` (18 test) |
| `03-e2e-playwright.txt` | 9 test E2E di Google Chrome |
| `04-log-server-backend.txt` | log backend selama test E2E (tanpa password dan token) |
| `e2e-network.txt` | request yang dikirim browser ke API selama E2E (method, status, URL) |

Regression test: GitHub Actions menjalankan ketiga lapis test setiap push (`.github/workflows/ci.yml`).
Perubahan yang merusak login, CRUD, aturan role, atau kontrak API langsung membuat CI merah.

## Test integrasi backend (xUnit, 22 test)

Setiap kelas test menyalakan API sungguhan di memori (`WebApplicationFactory<Program>`) dengan file
SQLite sementara, menerapkan migration, dan membuat akun admin khusus test.

| Test | Jalur | Harapan |
|---|---|---|
| `Login_admin_benar_dapat_token` | happy | 200, token tidak kosong, role Admin |
| `Login_password_salah_ditolak_401` | negative | 401, "Username atau password salah." |
| `Register_password_lemah_ditolak_400` | negative | 400, "Password harus ada huruf dan angka." |
| `Register_username_sudah_dipakai_409` | negative | 409 |
| `Me_tanpa_token_401` | negative | 401 |
| `Me_pakai_token_200_dan_passwordHash_tidak_ikut` | happy | 200, tidak ada field `passwordHash` |
| `Token_dipalsukan_ditolak_401` | negative | 401 |
| `Daftar_user_pakai_role_User_ditolak_403` | negative | 403 |
| `Daftar_user_pakai_role_Admin_200` | happy | 200 |
| `GetAll_tanpa_login_dapat_data_contoh` | happy | 200, data contoh ada |
| `Search_nama_produk_tidak_peduli_huruf_besar_kecil` | happy | `?search=MOUSE` menemukan "Mouse Wireless" |
| `Create_tanpa_token_401` | negative | 401 |
| `Create_data_tidak_valid_400_dengan_error_per_field` | negative | 400, error di `Name`, `Price`, `Stock` |
| `Create_kategori_tidak_ada_400` | negative | 400, error di `CategoryId` |
| `Crud_lengkap_create_read_update_delete` | happy | 201, 200, 204, 204, lalu 404 setelah dihapus |
| `User_biasa_boleh_tambah_produk_tapi_tidak_boleh_hapus` | negative | tambah 201, hapus 403, produk masih ada |
| `Update_produk_yang_tidak_ada_404` | negative | 404 |
| `Json_rusak_400_dengan_pesan_jelas` | negative | 400, "Format JSON tidak valid" |
| `Create_kategori_nama_dobel_409` | negative | 409 |
| `Hapus_kategori_produknya_tetap_ada_tanpa_kategori` | happy | 204, `categoryId` produk jadi `null` |
| `Cors_origin_frontend_diizinkan` | happy | preflight dari `localhost:4200` dapat header CORS |
| `Cors_origin_asing_tidak_dapat_header` | negative | preflight dari situs lain tanpa header CORS |

## Unit test frontend (Vitest, 18 test)

| File | Yang dicek |
|---|---|
| `core/api-error.spec.ts` | ProblemDetails 400 dipecah per field; `detail` diutamakan; status 0 berarti backend mati |
| `core/auth.service.spec.ts` | login menyimpan token dan role; logout menghapus sesi; sesi kedaluwarsa dibuang |
| `core/guards.spec.ts` | tamu diarahkan ke `/login?returnUrl=...`; User ditolak dari halaman admin; Admin boleh |
| `core/auth.interceptor.spec.ts` | token ditempel ke request API; tidak dikirim ke domain lain; 401 membuat user logout |
| `core/api.services.spec.ts` | query `search`/`categoryId`; PUT dan DELETE ke `/products/{id}` |
| `app.spec.ts` | tamu melihat tombol Masuk; admin melihat nama, role, dan menu Pengguna |

## Test E2E (Playwright, 9 test)

Menjalankan aplikasi di Google Chrome terhadap backend dan frontend yang sedang berjalan, mengikuti
urutan demo. Setiap langkah yang mengubah data dicek ulang lewat API, jadi yang dibuktikan adalah
data di database, bukan hanya tampilan.

| Test | Langkah | Bukti di server |
|---|---|---|
| 1. Aplikasi dibuka | buka `/`, diarahkan ke `/produk`, tabel tampil, tanpa error JavaScript | `GET /api/products` 200 |
| 2. Login | password salah lalu password benar | `POST /auth/login` 401 lalu 200, sesi tersimpan |
| 3. Read | jumlah baris tabel = jumlah data dari API | `GET /api/products` 200 |
| 4. Create | isi form, simpan | `POST /api/products` 201, dicari lagi lewat API, `updatedBy = admin` |
| 5. Update | ubah nama, harga, stok | `PUT` 204, stok di API jadi 4 |
| 6. Delete | Hapus, konfirmasi, Ya | `DELETE` 204, `GET /api/products/{id}` 404 |
| 7. Invalid request | harga -5 ditahan form; nama spasi dikirim | `POST` 400, pesan backend muncul di field Nama |
| 8. Protected feature | tamu buka `/produk/baru`; login sebagai User; buka `/pengguna` | API tanpa token 401, hapus dengan token User 403 |
| Swagger UI | buka `http://localhost:5116/` | `GET /api/users` dengan token admin 200 |

## Build

| Bagian | Perintah | Hasil |
|---|---|---|
| Backend | `dotnet build backend/InvenToko.slnx` | 0 warning, 0 error |
| Frontend | `cd frontend && npm run build` | bundle awal 287 kB (77 kB setelah kompresi), tiap halaman di-lazy load |

Error yang ditemukan dan diperbaiki selama integrasi:

| Masalah | Penyebab | Perbaikan |
|---|---|---|
| Warning NU1903 saat build backend | `Microsoft.Bcl.Cryptography` 10.0.2 (dibawa JwtBearer) kena advisory GHSA-jhxf-6qff-p2jg | paket dinaikkan ke 10.0.16 di `.csproj` |
| Build Angular gagal TS2349 di form produk | `create()` dan `update()` mengembalikan tipe Observable yang berbeda | variabel diberi tipe `Observable<unknown>` |
| Browser memblokir request dari Angular | CORS Tugas 2 hanya mengizinkan port 5173 dan 3000 | origin `http://localhost:4200` ditambahkan di `appsettings.Development.json` |
| Notifikasi menutupi baris tabel terakhir | posisi notifikasi di kanan bawah | dipindah ke kanan atas |
| Screenshot login tertangkap saat data belum muncul | test tidak menunggu tabel | test menunggu baris pertama tabel sebelum screenshot |
