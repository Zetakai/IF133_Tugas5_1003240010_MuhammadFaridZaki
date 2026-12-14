import { defineConfig } from '@playwright/test';

// test end-to-end: buka aplikasi di browser beneran (Google Chrome) lalu jalanin skenario demo
// backend (http://localhost:5116) dan frontend (http://localhost:4200) harus sudah jalan duluan
export default defineConfig({
  testDir: './tests',
  // skenario saling nyambung (tambah -> ubah -> hapus), jadi dijalankan berurutan
  fullyParallel: false,
  workers: 1,
  reporter: [['list']],
  use: {
    baseURL: 'http://localhost:4200',
    channel: 'chrome',
    viewport: { width: 1280, height: 800 },
    locale: 'id-ID',
    timezoneId: 'Asia/Jakarta',
  },
});
