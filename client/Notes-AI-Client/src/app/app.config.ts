import { ApplicationConfig, inject, provideBrowserGlobalErrorListeners, provideZonelessChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';

import { routes } from './app.routes';
import { HTTP_INTERCEPTORS, provideHttpClient, withInterceptors, withInterceptorsFromDi } from '@angular/common/http';
import { AuthTokenInterceptor } from './core/Interceptors/auth-token.interceptor';
import { AccountService } from './core/services/account.service';
import { provideAnimations } from '@angular/platform-browser/animations';
import { provideToastr } from 'ngx-toastr';
import { provideMarkdown } from 'ngx-markdown';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideRouter(routes),
    provideHttpClient(
     withInterceptorsFromDi(),
    ),
    {provide:HTTP_INTERCEPTORS, useClass: AuthTokenInterceptor, multi: true},
    provideAnimations(),
    provideToastr(),
    provideMarkdown()
  ]
};
