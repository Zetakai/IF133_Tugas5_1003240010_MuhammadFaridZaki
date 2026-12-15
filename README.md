# InvenToko: aplikasi inventaris toko (full-stack)

[![CI](https://github.com/Zetakai/IF133_Tugas5_1003240010_MuhammadFaridZaki/actions/workflows/ci.yml/badge.svg)](https://github.com/Zetakai/IF133_Tugas5_1003240010_MuhammadFaridZaki/actions/workflows/ci.yml)

Tugas 5 IF133 Pemrograman .NET, presentasi milestone integrasi full-stack.

| | |
|---|---|
| Nama | Muhammad Farid Zaki |
| NIM | 1003240010 |
| Prodi | Informatika, Institut Teknologi Tangerang Selatan |
| Mata kuliah | IF133 Pemrograman .NET, Ganjil 2026/2027 |

Slide presentasi: [`docs/presentasi/InvenToko_Tugas5_Presentasi.pptx`](docs/presentasi/InvenToko_Tugas5_Presentasi.pptx)
(versi PDF: [`InvenToko_Tugas5_Presentasi.pdf`](docs/presentasi/InvenToko_Tugas5_Presentasi.pdf)).
Video demo (cadangan jika live demo terganggu): [`docs/presentasi/Demo-InvenToko.mp4`](docs/presentasi/Demo-InvenToko.mp4).

## Project overview

Toko kecil biasanya mencatat stok barang di buku atau spreadsheet. Pemilik baru sadar barang habis
saat pembeli menanyakannya, dan tidak ada catatan siapa yang terakhir mengubah data. InvenToko
menyimpan daftar produk dan kategori di satu database, menandai stok yang menipis, dan mencatat
siapa yang terakhir mengubah setiap produk.

Pengguna utama:

- Admin (pemilik toko): mengelola semua data, termasuk menghapus produk dan kategori, dan melihat
  daftar pengguna.
- User (staf/kasir): menambah dan mengubah produk serta kategori, tapi tidak boleh menghapus.
- Tamu: hanya melihat daftar produk dan kategori.

Fitur yang sudah jalan di milestone ini:

- Login dan daftar akun dengan JWT. Akun baru selalu role User.
- CRUD produk dari UI sampai database, lengkap dengan pencarian nama dan filter kategori.
- Ringkasan di atas tabel: jumlah produk, total stok, nilai stok (harga x stok), dan jumlah
  produk yang stoknya di bawah 5.
- CRUD kategori. Kategori yang dihapus tidak ikut menghapus produknya.
- Halaman daftar pengguna khusus Admin.
- Validasi di form Angular dan di backend, dengan pesan error per field.

Backend melanjutkan API dari Tugas 2 (Product & Category, JWT, ProblemDetails). Yang ditambahkan
di Tugas 5: frontend Angular, CORS untuk Angular, pencarian produk, kolom `UpdatedAt`/`UpdatedBy`
beserta migration-nya, migration otomatis saat Development, test integrasi backend, unit test
frontend, test E2E, dan CI.

## Architecture

```mermaid
flowchart LR
    subgraph Browser["Browser (localhost:4200)"]
        UI["Angular 22<br/>halaman + reactive form"]
        SVC["Service HttpClient<br/>api.services.ts"]
        INT["authInterceptor<br/>tempel Bearer token, tangani 401"]
        G["Route guard<br/>authGuard / adminGuard"]
        LS[("localStorage<br/>sesi + token")]
        UI --> SVC --> INT
        G -.cek sesi.-> LS
        INT -.baca token.-> LS
    end

    subgraph API["ASP.NET Core 10 Web API (localhost:5116)"]
        MW["Middleware: logging, error handler,<br/>CORS, JWT authentication, authorization"]
        C["Controller<br/>Auth, Products, Categories, Users"]
        S["Service<br/>aturan bisnis"]
        T["TokenService<br/>buat JWT HS256"]
        MW --> C --> S
        C --> T
    end

    DB[("SQLite<br/>inventoko.db<br/>EF Core migration")]
    SEC[["user-secrets / env var<br/>Jwt:Key, password admin"]]

    INT -- "HTTP JSON<br/>Authorization: Bearer" --> MW
    S --> DB
    T -.kunci.-> SEC
```

Alur satu request, misalnya simpan produk baru:

1. Form Angular lolos validasi, lalu `ProductService.create()` memanggil `POST /api/products`.
2. `authInterceptor` menambahkan header `Authorization: Bearer <token>` dari sesi login.
3. Di backend, request lewat middleware logging, error handler, CORS (origin `localhost:4200`
   diizinkan), lalu JWT dicek (tanda tangan, issuer, audience, masa berlaku).
4. `[Authorize]` di controller memastikan user sudah login. Data annotation di DTO memvalidasi isi
   body, lalu `ProductService` mengecek `categoryId` dan menyimpan lewat EF Core ke SQLite.
5. API menjawab 201 berisi `ProductDto`. Angular menampilkan notifikasi lalu kembali ke daftar
   produk, yang memuat ulang data dari `GET /api/products`.
6. Kalau ada error, API selalu menjawab ProblemDetails. `toApiError()` di frontend mengubahnya
   menjadi pesan umum dan pesan per field di form.

Frontend, backend, dan database dipisah supaya tiap bagian bisa diganti tanpa membongkar yang lain.
Angular bisa diganti aplikasi mobile yang memakai API yang sama, dan SQLite bisa diganti SQL Server
atau PostgreSQL hanya dengan mengganti provider EF Core dan connection string.

### Struktur folder

```
IF133_Tugas5_1003240010_MuhammadFaridZaki/
├── backend/
│   ├── InvenToko.slnx
│   ├── InvenToko.Api/            # ASP.NET Core Web API
│   │   ├── Controllers/          # Auth, Products, Categories, Users, Diagnostics
│   │   ├── Services/             # ProductService, CategoryService, AuthService, TokenService
│   │   ├── Dtos/                 # request dan response API
│   │   ├── Entities/             # bentuk tabel: Product, Category, User
│   │   ├── Data/                 # AppDbContext, DbInitializer (migration + akun admin)
│   │   ├── Migrations/           # 4 migration EF Core
│   │   ├── Errors/, Middleware/, Validation/, Mappings/, Options/
│   │   └── InvenToko.Api.http    # contoh request
│   └── InvenToko.Api.Tests/      # 22 test integrasi (xUnit + WebApplicationFactory)
├── frontend/                     # Angular 22
│   └── src/app/
│       ├── core/                 # model, service HTTP, auth, interceptor, guard, format Rupiah
│       └── pages/                # login, register, products, categories, users
├── e2e/                          # 9 test Playwright (skenario demo)
├── docs/
│   ├── api-contract.md
│   ├── testing.md
│   ├── screenshots/              # screenshot aplikasi dan output terminal
│   ├── evidence/                 # output asli build, test, log server, log network
│   └── presentasi/               # slide PPTX + PDF, video demo
└── .github/workflows/ci.yml      # build + semua test di GitHub Actions
```

### Data model

```mermaid
erDiagram
    CATEGORY ||--o{ PRODUCT : "punya"
    CATEGORY {
        int Id PK
        string Name "unik, 3-50 karakter"
    }
    PRODUCT {
        int Id PK
        string Name "3-100 karakter"
        string Description "opsional, maks 250"
        decimal Price "disimpan TEXT di SQLite"
        int Stock
        int CategoryId FK "boleh NULL"
        datetime UpdatedAt
        string UpdatedBy "username terakhir yang mengubah"
    }
    USER {
        int Id PK
        string Username "unik, NOCASE"
        string PasswordHash "PBKDF2, tidak pernah dikirim ke client"
        string Role "Admin atau User"
        datetime CreatedAt
    }
```

Keputusan desain di data model:

- Relasi Category ke Product adalah satu ke banyak dengan `ON DELETE SET NULL`. Menghapus
  kategori tidak boleh ikut menghapus barang di gudang.
- `Price` bertipe `decimal` di C# dan disimpan sebagai TEXT, karena SQLite tidak punya tipe decimal
  dan REAL bisa membulatkan harga.
- Nama kategori dan username diberi unique index. Username memakai collation `NOCASE` supaya
  `Admin` dan `admin` dianggap sama.
- `UpdatedBy` menyimpan username, bukan foreign key ke `Users`. Catatan siapa yang mengubah tetap
  ada walaupun akunnya nanti dihapus. Konsekuensinya, kalau username diganti, catatan lama tidak
  ikut berubah.

## Prerequisites

| Kebutuhan | Versi yang dipakai | Catatan |
|---|---|---|
| .NET SDK | 10.0.401 (`net10.0`) | |
| Node.js | 26.7.0 | Angular 22 butuh Node `^22.22.3`, `^24.15.0`, atau `>=26` |
| npm | 11.19.0 | |
| Database | SQLite (file, lewat EF Core 10.0.16) | tidak perlu install server database |
| `dotnet-ef` | 10.0.13 | opsional, hanya untuk membuat migration baru |
| Google Chrome | versi terbaru | hanya untuk test E2E |

## Run backend

```bash
cd backend/InvenToko.Api

# 1. Secret disimpan di user-secrets (di luar folder project, tidak ikut git)
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)"
dotnet user-secrets set "SeedAdmin:Password" "<password-admin-minimal-8-karakter>"

# 2. Restore, build, run
dotnet restore
dotnet build
dotnet run --launch-profile http
```

Di Windows PowerShell, ganti perintah `openssl` dengan:

```powershell
dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 })))
```

API jalan di `http://localhost:5116` dan Swagger UI di `http://localhost:5116/`.

Database: saat environment Development, aplikasi menerapkan semua migration sendiri waktu start
(`Database:MigrateOnStartup = true` di `appsettings.Development.json`), lalu membuat akun `admin`
dari `SeedAdmin:Password`. File `inventoko.db` dibuat di folder `InvenToko.Api` dan tidak ikut
di-commit. Kalau ingin menerapkan migration secara manual:

```bash
dotnet tool install --global dotnet-ef
dotnet ef database update --project backend/InvenToko.Api
```

Kalau `Jwt:Key` belum diset, aplikasi sengaja berhenti dengan pesan cara mengisinya.

Konfigurasi per environment:

| Kunci | `appsettings.json` (Production) | `appsettings.Development.json` |
|---|---|---|
| `Cors:AllowedOrigins` | kosong, tidak ada origin lain | `http://localhost:4200` |
| `Database:MigrateOnStartup` | `false` | `true` |
| Log aplikasi | Information | Debug |
| Swagger UI | mati | aktif |

## Run frontend

```bash
cd frontend
npm install
npm start
```

Buka `http://localhost:4200`. Alamat API diambil dari
`src/environments/environment.development.ts` (`http://localhost:5116/api`). Build production
(`npm run build`) memakai `src/environments/environment.ts` dengan `apiUrl: '/api'`, artinya API
diharapkan berada di domain yang sama dengan frontend.

## API / Auth

Daftar endpoint, bentuk request/response, dan status code ada di
[`docs/api-contract.md`](docs/api-contract.md). Ringkasnya:

| Endpoint | Tamu | User | Admin |
|---|---|---|---|
| `POST /api/auth/register`, `POST /api/auth/login` | boleh | boleh | boleh |
| `GET` produk dan kategori | boleh | boleh | boleh |
| `POST`/`PUT` produk dan kategori | 401 | boleh | boleh |
| `DELETE` produk dan kategori | 401 | 403 | boleh |
| `GET /api/users`, `GET /api/auth/me` | 401 | `me` boleh, `users` 403 | boleh |

Alur login dan request yang dilindungi:

```mermaid
sequenceDiagram
    actor U as User
    participant A as Angular
    participant API as ASP.NET Core API
    participant DB as SQLite

    U->>A: isi username + password
    A->>API: POST /api/auth/login
    API->>DB: cari user, cek hash password (PBKDF2)
    API-->>A: 200 { accessToken, expiresAt, role }
    A->>A: simpan sesi di localStorage
    U->>A: klik Hapus produk
    A->>API: DELETE /api/products/6<br/>Authorization: Bearer token
    API->>API: cek tanda tangan, issuer, audience, expired, role
    alt role Admin
        API->>DB: hapus produk
        API-->>A: 204
    else role User
        API-->>A: 403 ProblemDetails
    else token kedaluwarsa
        API-->>A: 401, interceptor logout lalu ke /login
    end
```

Authentication menjawab "siapa kamu" (login menghasilkan JWT yang berisi `sub`, `unique_name`,
dan `role`, berlaku 60 menit). Authorization menjawab "boleh apa" (`[Authorize]` dan
`[Authorize(Roles = "Admin")]` di controller). Di frontend, tombol Hapus dan menu Pengguna
disembunyikan untuk role User dan route guard menolak halaman yang tidak boleh dibuka. Itu hanya
untuk kenyamanan. Penjaga yang sebenarnya tetap backend, jadi request langsung dengan token User
tetap mendapat 403.

CORS hanya mengizinkan origin dari konfigurasi, method `GET, POST, PUT, DELETE`, dan header
`Content-Type, Authorization`. Aplikasi tidak memakai `AllowAnyOrigin()`. Kalau origin dibuka untuk
semua situs, halaman lain bisa memanggil API ini dari browser pengguna dan membaca jawabannya.

Error dan log: semua exception ditangkap `GlobalExceptionHandler` dan dijawab dengan ProblemDetails
yang memuat `traceId`. Stack trace hanya ditulis di log server. Setiap request `/api` dicatat
(method, path, status, durasi, user, traceId) tanpa body, header, password, atau token. Contoh
log asli: [`docs/evidence/04-log-server-backend.txt`](docs/evidence/04-log-server-backend.txt).

## Testing

Ada tiga lapis test, dan ketiganya dijalankan GitHub Actions setiap push
(`.github/workflows/ci.yml`):

| Lapis | Alat | Jumlah | Perintah |
|---|---|---|---|
| Integrasi backend | xUnit + `WebApplicationFactory`, database SQLite sementara | 22 | `dotnet test backend/InvenToko.slnx` |
| Unit frontend | Vitest (`ng test`) | 18 | `cd frontend && npm test` |
| End-to-end | Playwright + Google Chrome, backend dan frontend asli | 9 | lihat di bawah |

Test E2E butuh backend dan frontend yang sudah jalan:

```bash
cd e2e
npm install
E2E_ADMIN_PASSWORD="<password-admin>" npx playwright test
```

Hasil skenario demo minimum (bagian F soal), semua dari run E2E terakhir:

| No | Skenario | Hasil | Bukti |
|---|---|---|---|
| 1 | Aplikasi dibuka | UI tampil tanpa error JavaScript | [01](docs/screenshots/01-aplikasi-dibuka.png) |
| 2 | Login | password salah 401 dengan pesan jelas, password benar 200 + token | [02a](docs/screenshots/02a-login-gagal.png), [02b](docs/screenshots/02b-login-berhasil.png) |
| 3 | Read data | isi tabel sama dengan response `GET /api/products` | [03](docs/screenshots/03-read-data.png) |
| 4 | Create | POST 201, baris baru muncul, dicek ulang lewat API | [04a](docs/screenshots/04a-form-tambah.png), [04b](docs/screenshots/04b-produk-ditambah.png) |
| 5 | Update | PUT 204, perubahan terlihat, stok 4 ditandai menipis | [05](docs/screenshots/05-produk-diubah.png) |
| 6 | Delete | DELETE 204, baris hilang, `GET` produk itu jadi 404 | [06a](docs/screenshots/06a-konfirmasi-hapus.png), [06b](docs/screenshots/06b-produk-dihapus.png) |
| 7 | Invalid request | harga minus ditahan form; nama berisi spasi ditolak backend 400 dan pesannya muncul di field | [07a](docs/screenshots/07a-validasi-frontend.png), [07b](docs/screenshots/07b-validasi-backend-400.png) |
| 8 | Protected feature | tamu diarahkan ke login; User ditolak dari halaman admin; API hapus dengan token User 403 | [08a](docs/screenshots/08a-guard-belum-login.png), [08b](docs/screenshots/08b-guard-role-user.png), [08c](docs/screenshots/08c-halaman-admin.png) |

Output terminal dari run terakhir (log aplikasi di antara hasil test disembunyikan di gambar
pertama, versi lengkapnya ada di `docs/evidence/01-backend-build-test.txt`):

![build dan test backend](docs/screenshots/10-terminal-backend-build-test.png)
![build dan test frontend](docs/screenshots/11-terminal-frontend-build-test.png)
![test e2e](docs/screenshots/12-terminal-e2e.png)

Daftar lengkap test (happy path dan negative path) ada di [`docs/testing.md`](docs/testing.md).
Output asli build dan test ada di [`docs/evidence/`](docs/evidence/), termasuk daftar request yang
dikirim browser selama E2E (`e2e-network.txt`), pengganti screenshot tab Network DevTools.

## Known issues

| Masalah | Severity | Dampak | Workaround | Rencana |
|---|---|---|---|---|
| Token JWT disimpan di `localStorage` | sedang | kalau suatu saat ada celah XSS, script jahat bisa membaca token | Angular sudah meng-escape semua teks di template; tidak ada `innerHTML` | pindah ke cookie `HttpOnly` + refresh token |
| Belum ada refresh token | rendah | setelah 60 menit pengguna harus login ulang | interceptor otomatis mengarahkan ke halaman login | refresh token bersamaan dengan perbaikan di atas |
| Daftar produk belum memakai pagination | rendah | lambat kalau produk mencapai ribuan | pencarian dan filter kategori | `?page=&pageSize=` di API dan tabel |
| Pesan validasi backend memakai nama field Inggris ("Name wajib diisi.") | rendah | sedikit janggal di UI berbahasa Indonesia | pesan tetap muncul di field yang benar | ganti pesan di DTO memakai `[Display(Name = ...)]` |
| Belum ada riwayat barang masuk/keluar | fitur belum ada | stok hanya bisa diubah lewat edit produk | kolom `UpdatedAt`/`UpdatedBy` | tabel `StockMovement` |
| Admin belum bisa mengganti role user dari UI | rendah | akun Admin hanya dari konfigurasi | ubah langsung di database | endpoint `PUT /api/users/{id}/role` |
| Migration lama `AddCategoryAndSeedData` (dari Tugas 2) memunculkan warning `PRAGMA foreign_keys` | rendah | hanya warning saat database dibuat | tidak perlu | dibiarkan, migration lama tidak diubah |
| Belum di-deploy | sedang | demo hanya di laptop | jalankan lokal | Docker Compose atau hosting satu domain untuk frontend + API |

## Next milestone (menuju UAS)

Tiga prioritas:

1. Stok masuk/keluar: tabel `StockMovement` (produk, jumlah, jenis, catatan, user, waktu), stok
   produk dihitung dari riwayat ini, dan halaman riwayat per produk.
2. Keamanan sesi: cookie `HttpOnly` + refresh token, dan Admin bisa mengatur role user.
3. Siap dipakai: pagination dan sorting, laporan stok menipis, lalu deploy dengan Docker Compose
   dan pesan validasi yang konsisten berbahasa Indonesia.
