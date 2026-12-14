# API contract InvenToko

Base URL saat development: `http://localhost:5116/api`. Dokumentasi interaktif ada di Swagger UI
(`http://localhost:5116/`) dan contoh request siap pakai ada di
[`backend/InvenToko.Api/InvenToko.Api.http`](../backend/InvenToko.Api/InvenToko.Api.http).

Semua body memakai JSON. Endpoint yang butuh login menerima header
`Authorization: Bearer <accessToken>`.

## Daftar endpoint

| Method | Endpoint | Akses | Sukses | Gagal yang mungkin |
|---|---|---|---|---|
| POST | `/auth/register` | publik | 201 `UserDto` | 400 validasi, 409 username dipakai |
| POST | `/auth/login` | publik | 200 `TokenDto` | 400 validasi, 401 username/password salah |
| GET | `/auth/me` | login | 200 `UserDto` | 401 |
| GET | `/products?search=&categoryId=` | publik | 200 `ProductDto[]` | |
| GET | `/products/{id}` | publik | 200 `ProductDto` | 404 |
| POST | `/products` | login | 201 `ProductDto` + header `Location` | 400, 401 |
| PUT | `/products/{id}` | login | 204 | 400, 401, 404 |
| DELETE | `/products/{id}` | Admin | 204 | 401, 403, 404 |
| GET | `/categories` | publik | 200 `CategoryDto[]` | |
| GET | `/categories/{id}` | publik | 200 `CategoryDto` | 404 |
| GET | `/categories/{id}/products` | publik | 200 `ProductDto[]` | 404 |
| POST | `/categories` | login | 201 `CategoryDto` | 400, 401, 409 nama dipakai |
| PUT | `/categories/{id}` | login | 204 | 400, 401, 404, 409 |
| DELETE | `/categories/{id}` | Admin | 204 | 401, 403, 404 |
| GET | `/users` | Admin | 200 `UserDto[]` | 401, 403 |
| GET | `/diagnostics/error` | publik, hanya Development | 500 (simulasi error) | 404 di Production |

Alasan pemilihan method dan status code:

- GET hanya membaca, jadi aman diulang dan boleh publik (katalog produk memang boleh dilihat tamu).
- POST membuat data baru. Jawabannya 201 beserta data yang tersimpan dan header `Location`, jadi
  frontend tidak perlu request ulang untuk tahu `id` baru.
- PUT mengganti seluruh isi produk/kategori. Jawabannya 204 karena frontend sudah memegang data
  yang dikirim.
- DELETE menjawab 204. Hapus hanya untuk Admin karena data yang terhapus tidak bisa dikembalikan.
- 401 berarti belum login atau token tidak valid. 403 berarti sudah login tapi role-nya tidak cukup.
- 409 dipakai kalau datanya benar secara format tapi bentrok dengan data lain (nama kategori dobel).

## Bentuk data

```ts
// request POST /products dan PUT /products/{id}
{ name: string, description?: string, price: number, stock: number, categoryId?: number | null }

// ProductDto
{ id, name, description, price, stock, categoryId, categoryName, updatedAt, updatedBy }

// CategoryDto
{ id, name, productCount }

// TokenDto (response login)
{ accessToken, tokenType: "Bearer", expiresAt, username, role: "Admin" | "User" }

// UserDto (tidak pernah memuat passwordHash)
{ id, username, role, createdAt }
```

Aturan validasi (sama di backend dan di form Angular):

| Field | Aturan |
|---|---|
| `name` produk | wajib, 3-100 karakter, tidak boleh isinya spasi saja |
| `description` | opsional, maksimal 250 karakter |
| `price` | wajib, 0 sampai 999.999.999 |
| `stock` | wajib, bilangan bulat 0 sampai 1.000.000 |
| `categoryId` | opsional, kalau diisi harus ada di database |
| `name` kategori | wajib, 3-50 karakter, unik |
| `username` | 3-30 karakter, huruf/angka/underscore, unik (tidak peduli huruf besar/kecil) |
| `password` | 8-64 karakter, harus ada huruf dan angka |

## Contoh request dan response

Diambil dari API yang sedang berjalan. Token dipotong.

**Login**, `POST /auth/login` dengan `{ "username": "admin", "password": "..." }`, jawaban 200:

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...(dipotong)",
  "tokenType": "Bearer",
  "expiresAt": "2026-12-14T13:14:16.9460501Z",
  "username": "admin",
  "role": "Admin"
}
```

**Tambah produk**, `POST /products`, jawaban 201:

```json
{
  "id": 7,
  "name": "Flashdisk 64GB",
  "description": "USB 3.2",
  "price": 85000,
  "stock": 20,
  "categoryId": 3,
  "categoryName": "Aksesoris Komputer",
  "updatedAt": "2026-12-14T12:14:16.9584614Z",
  "updatedBy": "admin"
}
```

Semua error memakai format ProblemDetails (RFC 9110) yang sama, ditambah `traceId` untuk
mencocokkan dengan log server.

**Validasi gagal**, `POST /products` dengan `{ "name": "   ", "price": -5 }`, jawaban 400:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Data yang dikirim tidak valid.",
  "status": 400,
  "instance": "/api/products",
  "errors": {
    "Name": ["Name wajib diisi.", "Name tidak boleh kosong atau isinya spasi saja."],
    "Price": ["Price harus antara 0 sampai 999.999.999."],
    "Stock": ["Stock wajib diisi."]
  },
  "traceId": "00-fc2eadab6fcf130282852665af36c03c-63d16ae8314c5eb2-00"
}
```

**Tanpa token**, `POST /products`, jawaban 401:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Belum login.",
  "status": 401,
  "detail": "Endpoint ini butuh login. Kirim header Authorization: Bearer <token>.",
  "instance": "/api/products",
  "traceId": "00-4351c9c120da83749da418653197b699-dbb18c636bb6dabd-00"
}
```

**Data tidak ada**, `GET /products/999`, jawaban 404:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Product tidak ditemukan.",
  "status": 404,
  "detail": "Product dengan id 999 tidak ada di database.",
  "instance": "/api/products/999",
  "traceId": "00-0768b8139fcd697aacb3e62904c6db8c-91b44af90b76d5fc-00"
}
```

**Nama kategori dobel**, `POST /categories` dengan `{ "name": "Elektronik" }`, jawaban 409:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Nama category sudah dipakai.",
  "status": 409,
  "detail": "Category dengan nama 'Elektronik' sudah ada.",
  "instance": "/api/categories",
  "traceId": "00-e731916b847694de3c2f453e84d045e9-ddb1ff87a6d07b24-00"
}
```

## Cara kontrak ini dijaga tetap sama di frontend dan backend

- Interface TypeScript di `frontend/src/app/core/models.ts` disalin dari DTO di
  `backend/InvenToko.Api/Dtos`. Nama field JSON memakai camelCase (bawaan ASP.NET Core).
- Semua URL endpoint di frontend hanya ada di `frontend/src/app/core/api.services.ts`.
  Alamat server diambil dari `environment.apiUrl`, jadi komponen tidak pernah menulis URL sendiri.
- Test integrasi backend mengecek status code dan isi response tiap endpoint penting, jadi
  perubahan perilaku API ketahuan.
- Test E2E membaca JSON dari API memakai nama field yang dipakai Angular (`name`, `updatedBy`,
  `accessToken`) lalu membandingkannya dengan isi tabel di UI. Kalau field di backend diganti
  nama tanpa mengubah frontend, test ini gagal.
