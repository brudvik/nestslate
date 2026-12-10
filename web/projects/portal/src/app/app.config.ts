import { provideHttpClient, withFetch } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { PHOTO_URLS } from 'widgets';
import { PhotosApi } from './core/family/photos-api';
import { provideI18n } from './core/i18n/i18n.providers';
import { routes } from './app.routes';

/** Application-wide providers for NestSlate Studio and Admin. */
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withFetch()),
    provideRouter(routes, withComponentInputBinding()),
    ...provideI18n(),
    { provide: PHOTO_URLS, useExisting: PhotosApi },
  ],
};
