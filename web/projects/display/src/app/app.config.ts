import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideDisplayI18n } from './core/display-i18n';

/** Application-wide providers for NestSlate Display. No router: what to show follows the connection state. */
export const appConfig: ApplicationConfig = {
  providers: [provideBrowserGlobalErrorListeners(), ...provideDisplayI18n()],
};
