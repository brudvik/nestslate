import { HttpClient } from '@angular/common/http';
import { EnvironmentProviders, Injectable, inject, isDevMode, provideAppInitializer } from '@angular/core';
import { Translation, TranslocoLoader, provideTransloco } from '@jsverse/transloco';
import { LANGUAGES, LanguageService } from './language.service';

/** Loads `public/i18n/{lang}.json`. Every key must exist in both files; NestSlate.ArchitectureTests checks it. */
@Injectable({ providedIn: 'root' })
export class TranslocoHttpLoader implements TranslocoLoader {
  private readonly http = inject(HttpClient);

  /**
   * @param lang The language to load.
   * @returns The translations for that language.
   */
  getTranslation(lang: string) {
    return this.http.get<Translation>(`i18n/${lang}.json`);
  }
}

/**
 * Transloco set up for NestSlate (Norwegian and English, switchable at runtime) and the start-up language choice.
 * @returns Providers for `app.config.ts`.
 */
export function provideI18n(): EnvironmentProviders[] {
  return [
    provideTransloco({
      config: {
        availableLangs: [...LANGUAGES],
        defaultLang: 'nb',
        fallbackLang: 'nb',
        reRenderOnLangChange: true,
        prodMode: !isDevMode(),
      },
      loader: TranslocoHttpLoader,
    }) as unknown as EnvironmentProviders,
    provideAppInitializer(() => inject(LanguageService).init()),
  ];
}
