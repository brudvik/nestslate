import { HttpClient, provideHttpClient, withFetch } from '@angular/common/http';
import { EnvironmentProviders, Injectable, inject, isDevMode, provideAppInitializer } from '@angular/core';
import { Translation, TranslocoLoader, TranslocoService, provideTransloco } from '@jsverse/transloco';

/** Loads `public/i18n/{lang}.json`; every key must exist in both files (NestSlate.ArchitectureTests checks it). */
@Injectable({ providedIn: 'root' })
export class DisplayTranslationLoader implements TranslocoLoader {
  private readonly http = inject(HttpClient);

  /**
   * @param lang The language to load.
   * @returns Its translations.
   */
  getTranslation(lang: string) {
    return this.http.get<Translation>(`i18n/${lang}.json`);
  }
}

/**
 * The display's language before it is paired: the browser's, Norwegian for nb/nn/no, English for en, else Norwegian.
 * Once paired the family's language is used instead.
 * @param browserLanguages `navigator.languages`.
 * @returns `nb` or `en`.
 */
export function browserLanguage(browserLanguages: readonly string[]): 'nb' | 'en' {
  for (const tag of browserLanguages) {
    const base = tag.toLowerCase().split('-')[0];
    if (base === 'nb' || base === 'nn' || base === 'no') return 'nb';
    if (base === 'en') return 'en';
  }
  return 'nb';
}

/**
 * Switches the display's language and `<html lang>`.
 * @param transloco The translation service.
 * @param language `nb` or `en`; anything else means Norwegian.
 */
export function useLanguage(transloco: TranslocoService, language: string | null | undefined): void {
  const lang = language === 'en' ? 'en' : 'nb';
  transloco.setActiveLang(lang);
  document.documentElement.lang = lang;
}

/**
 * HTTP, Transloco (nb and en) and the start-up language for NestSlate Display.
 * @returns Providers for `app.config.ts`.
 */
export function provideDisplayI18n(): EnvironmentProviders[] {
  return [
    provideHttpClient(withFetch()) as unknown as EnvironmentProviders,
    provideTransloco({
      config: { availableLangs: ['nb', 'en'], defaultLang: 'nb', fallbackLang: 'nb', reRenderOnLangChange: true, prodMode: !isDevMode() },
      loader: DisplayTranslationLoader,
    }) as unknown as EnvironmentProviders,
    provideAppInitializer(() => useLanguage(inject(TranslocoService), browserLanguage(navigator.languages ?? [navigator.language]))),
  ];
}
