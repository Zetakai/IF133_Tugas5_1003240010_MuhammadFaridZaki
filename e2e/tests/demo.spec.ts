import { APIRequestContext, Page, expect, test } from '@playwright/test';

// 8 skenario demo minimum dari soal Tugas 5 (bagian F), plus halaman Swagger

const API = 'http://localhost:5116/api';

// password admin diambil dari environment variable, ga ditulis di kode
const ADMIN_PASSWORD = process.env.E2E_ADMIN_PASSWORD ?? '';

// nama produk unik biar ga bentrok sama data lain
const stamp = Date.now().toString().slice(-5);
const productName = `Flashdisk 64GB ${stamp}`;
const productNameEdited = `Flashdisk 128GB ${stamp}`;

async function login(page: Page, username: string, password: string): Promise<void> {
  await page.goto('/login');
  await page.getByLabel('Username').fill(username);
  await page.getByLabel('Password').fill(password);
  await page.getByRole('button', { name: 'Masuk' }).click();
  await expect(page.locator('.who')).toContainText(username);
}

async function adminToken(request: APIRequestContext): Promise<string> {
  const res = await request.post(`${API}/auth/login`, { data: { username: 'admin', password: ADMIN_PASSWORD } });
  return (await res.json()).accessToken;
}

test.describe.serial('Skenario demo InvenToko', () => {
  test.beforeAll(() => {
    if (!ADMIN_PASSWORD) {
      throw new Error('Set dulu E2E_ADMIN_PASSWORD (password admin dari user-secrets backend).');
    }
  });

  test('1. Aplikasi dibuka: UI tampil tanpa error', async ({ page }) => {
    const errors: string[] = [];
    page.on('pageerror', (e) => errors.push(e.message));

    await page.goto('/');

    await expect(page).toHaveURL(/\/produk$/);
    await expect(page.getByRole('heading', { name: 'Produk' })).toBeVisible();
    await expect(page.locator('tbody tr').first()).toBeVisible();
    expect(errors).toEqual([]);
  });

  test('2. Login: password salah ditolak, password benar dapat token', async ({ page }) => {
    await page.goto('/login');
    await page.getByLabel('Username').fill('admin');
    await page.getByLabel('Password').fill('passwordSalah1');
    await page.getByRole('button', { name: 'Masuk' }).click();
    await expect(page.getByRole('alert')).toHaveText('Username atau password salah.');

    await page.getByLabel('Password').fill(ADMIN_PASSWORD);
    const loginResponse = page.waitForResponse(`${API}/auth/login`);
    await page.getByRole('button', { name: 'Masuk' }).click();
    expect((await loginResponse).status()).toBe(200);

    await expect(page.locator('.who')).toContainText('admin');
    await expect(page.locator('.who .badge')).toHaveText('Admin');
    const session = await page.evaluate(() => localStorage.getItem('inventoko.session'));
    expect(session).toContain('accessToken');
    await expect(page.locator('tbody tr').first()).toBeVisible();
  });

  test('3. Read: frontend mengambil data dari API', async ({ page }) => {
    const response = page.waitForResponse((r) => r.url() === `${API}/products` && r.request().method() === 'GET');
    await page.goto('/produk');
    const products = await (await response).json();

    await expect(page.locator('tbody tr')).toHaveCount(products.length);
    await expect(page.locator('tbody tr').first()).toContainText(products[0].name);
  });

  test('4. Create: tambah produk lewat form, tersimpan di database', async ({ page, request }) => {
    await login(page, 'admin', ADMIN_PASSWORD);
    await page.getByRole('link', { name: '+ Tambah produk' }).click();
    await expect(page).toHaveURL(/\/produk\/baru$/);

    await page.getByLabel('Nama produk').fill(productName);
    await page.getByLabel('Deskripsi').fill('USB 3.2, demo Tugas 5');
    await page.getByLabel('Harga (Rp)').fill('85000');
    await page.getByLabel('Stok').fill('20');
    await page.getByLabel('Kategori').selectOption({ label: 'Aksesoris Komputer' });

    const created = page.waitForResponse((r) => r.url() === `${API}/products` && r.request().method() === 'POST');
    await page.getByRole('button', { name: 'Tambah produk' }).click();
    expect((await created).status()).toBe(201);

    await expect(page).toHaveURL(/\/produk$/);
    await expect(page.locator('tr', { hasText: productName })).toContainText('Rp 85.000');

    // cek langsung ke API: datanya beneran ada di database
    const list = await (await request.get(`${API}/products?search=${encodeURIComponent(productName)}`)).json();
    expect(list).toHaveLength(1);
    expect(list[0].updatedBy).toBe('admin');
  });

  test('5. Update: ubah produk, perubahan tersimpan', async ({ page, request }) => {
    await login(page, 'admin', ADMIN_PASSWORD);
    await page.goto('/produk');
    await page.locator('tr', { hasText: productName }).getByRole('link', { name: 'Ubah' }).click();
    await expect(page.getByLabel('Nama produk')).toHaveValue(productName);

    await page.getByLabel('Nama produk').fill(productNameEdited);
    await page.getByLabel('Harga (Rp)').fill('120000');
    await page.getByLabel('Stok').fill('4');

    const updated = page.waitForResponse((r) => r.request().method() === 'PUT');
    await page.getByRole('button', { name: 'Simpan perubahan' }).click();
    expect((await updated).status()).toBe(204);

    const row = page.locator('tr', { hasText: productNameEdited });
    await expect(row).toContainText('Rp 120.000');
    await expect(row.locator('.stock')).toHaveClass(/stock-low/);

    const list = await (await request.get(`${API}/products?search=${encodeURIComponent(productNameEdited)}`)).json();
    expect(list[0].stock).toBe(4);
  });

  test('6. Delete: hapus produk, hilang dari UI dan server', async ({ page, request }) => {
    await login(page, 'admin', ADMIN_PASSWORD);
    await page.goto('/produk');
    const row = page.locator('tr', { hasText: productNameEdited });
    const id = (await (await request.get(`${API}/products?search=${encodeURIComponent(productNameEdited)}`)).json())[0].id;

    await row.getByRole('button', { name: 'Hapus' }).click();
    await expect(row).toContainText('Hapus?');

    const deleted = page.waitForResponse((r) => r.request().method() === 'DELETE');
    await row.getByRole('button', { name: 'Ya, hapus' }).click();
    expect((await deleted).status()).toBe(204);

    await expect(page.locator('tr', { hasText: productNameEdited })).toHaveCount(0);

    expect((await request.get(`${API}/products/${id}`)).status()).toBe(404);
  });

  test('7. Invalid request: ditolak di frontend dan di backend', async ({ page }) => {
    await login(page, 'admin', ADMIN_PASSWORD);
    await page.goto('/produk/baru');

    // form kosong: ditahan validasi frontend, request ga dikirim
    await page.getByLabel('Harga (Rp)').fill('-5');
    await page.getByRole('button', { name: 'Tambah produk' }).click();
    await expect(page.locator('.field-error').first()).toBeVisible();
    await expect(page.getByText('Tidak boleh kurang dari 0.')).toBeVisible();

    // nama isinya spasi: lolos validasi frontend, ditolak backend (400)
    await page.getByLabel('Nama produk').fill('     ');
    await page.getByLabel('Harga (Rp)').fill('1000');
    await page.getByLabel('Stok').fill('1');
    const rejected = page.waitForResponse((r) => r.url() === `${API}/products` && r.request().method() === 'POST');
    await page.getByRole('button', { name: 'Tambah produk' }).click();
    expect((await rejected).status()).toBe(400);

    await expect(page.getByRole('alert')).toHaveText('Data yang dikirim tidak valid.');
    await expect(page.getByText('Name tidak boleh kosong atau isinya spasi saja.')).toBeVisible();
  });

  test('8. Protected feature: tanpa login / tanpa role ditolak', async ({ page, request }) => {
    // tamu buka halaman tambah produk -> diarahkan ke login
    await page.goto('/produk/baru');
    await expect(page).toHaveURL(/\/login\?returnUrl=%2Fproduk%2Fbaru$/);

    // API tanpa token -> 401
    const noToken = await request.post(`${API}/products`, { data: { name: 'Tanpa Token', price: 1, stock: 1 } });
    expect(noToken.status()).toBe(401);

    // user biasa (role User)
    const username = `kasir_${stamp}`;
    const password = 'Kasir12345';
    expect((await request.post(`${API}/auth/register`, { data: { username, password } })).status()).toBe(201);
    await login(page, username, password);
    await expect(page.locator('.who .badge')).toHaveText('User');
    await expect(page.getByRole('button', { name: 'Hapus' })).toHaveCount(0);
    await expect(page.getByRole('link', { name: 'Pengguna' })).toHaveCount(0);

    // buka halaman admin lewat URL langsung -> ditolak guard
    await page.goto('/pengguna');
    await expect(page).toHaveURL(/\/produk$/);
    await expect(page.locator('.notice')).toContainText('khusus Admin');

    // panggil API hapus pakai token User -> 403 dari backend
    const userToken = (await (await request.post(`${API}/auth/login`, { data: { username, password } })).json()).accessToken;
    const forbidden = await request.delete(`${API}/products/1`, { headers: { Authorization: `Bearer ${userToken}` } });
    expect(forbidden.status()).toBe(403);

    // admin bisa buka halaman pengguna
    await login(page, 'admin', ADMIN_PASSWORD);
    await page.goto('/pengguna');
    await expect(page.locator('tr', { hasText: username })).toContainText('User');
  });

  test('Dokumentasi API: Swagger UI', async ({ page, request }) => {
    await page.goto('http://localhost:5116/');
    await expect(page.getByText('InvenToko API - Inventaris Toko')).toBeVisible();

    // pastikan token admin masih bisa dipakai buat endpoint yang dilindungi
    const token = await adminToken(request);
    expect((await request.get(`${API}/users`, { headers: { Authorization: `Bearer ${token}` } })).status()).toBe(200);
  });
});
