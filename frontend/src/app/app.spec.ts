import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { SESSION_KEY } from './core/auth.service';

describe('App', () => {
  beforeEach(() => localStorage.clear());

  async function render(): Promise<HTMLElement> {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([]), provideHttpClient()],
    }).compileComponents();
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('tamu melihat tombol Masuk dan tidak melihat menu Pengguna', async () => {
    const el = await render();

    expect(el.querySelector('.brand')?.textContent).toContain('InvenToko');
    expect(el.textContent).toContain('Masuk');
    expect(el.textContent).not.toContain('Pengguna');
  });

  it('admin melihat nama, role, dan menu Pengguna', async () => {
    localStorage.setItem(
      SESSION_KEY,
      JSON.stringify({ accessToken: 't', expiresAt: new Date(Date.now() + 60_000).toISOString(), username: 'admin', role: 'Admin' }),
    );

    const el = await render();

    expect(el.querySelector('.who')?.textContent).toContain('admin');
    expect(el.querySelector('.badge')?.textContent).toContain('Admin');
    expect(el.textContent).toContain('Pengguna');
  });
});
