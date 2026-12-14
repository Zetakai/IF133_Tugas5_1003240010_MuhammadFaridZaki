import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { routes } from './app.routes';
import { authInterceptor } from './core/auth.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // withComponentInputBinding: parameter URL (misal :id) langsung masuk ke input() komponen
    provideRouter(routes, withComponentInputBinding()),
    // semua request lewat authInterceptor dulu (nempel token + urus 401)
    provideHttpClient(withInterceptors([authInterceptor])),
  ],
};
