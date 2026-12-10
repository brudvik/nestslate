import { ApplicationConfig, isDevMode, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideServiceWorker } from '@angular/service-worker';
import { PHOTO_URLS, SMART_HOME_SWITCH } from 'widgets';
import { provideDisplayI18n } from './core/display-i18n';
import { DisplayPhotos } from './core/display-photos';
import { DisplaySmartHome } from './core/display-smart-home';

/**
 * Application-wide providers for NestSlate Display. No router: what to show follows the connection state. The service
 * worker (production builds only) keeps the app itself available offline, so a display restarts without network.
 */
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    ...provideDisplayI18n(),
    { provide: PHOTO_URLS, useExisting: DisplayPhotos },
    { provide: SMART_HOME_SWITCH, useExisting: DisplaySmartHome },
    provideServiceWorker('ngsw-worker.js', { enabled: !isDevMode(), registrationStrategy: 'registerWhenStable:30000' }),
  ],
};
