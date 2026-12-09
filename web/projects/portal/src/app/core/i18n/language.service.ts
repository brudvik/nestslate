import { DOCUMENT } from '@angular/common';
import { Injectable, inject, signal } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';

/** Languages NestSlate supports; the first is the fallback. */
export const LANGUAGES = ['nb', 'en'] as const;

/** One of {@link LANGUAGES}. */
export type Language = (typeof LANGUAGES)[number];

const STORAGE_KEY = 'nestslate.language';

/**
 * Picks the starting language: a saved choice, else the browser's language (Norwegian Bokmål, Nynorsk and plain
 * «no» all map to `nb`), else Norwegian.
 * @param saved The saved choice, if any.
 * @param browserLanguages `navigator.languages`.
 * @returns The language to start with.
 */
export function pickLanguage(saved: string | null, browserLanguages: readonly string[]): Language {
  if (saved === 'nb' || saved === 'en') return saved;
  for (const tag of browserLanguages) {
    const base = tag.toLowerCase().split('-')[0];
    if (base === 'nb' || base === 'nn' || base === 'no') return 'nb';
    if (base === 'en') return 'en';
  }
  return 'nb';
}

/** The current language: switches Transloco, remembers the choice in this browser and sets `<html lang>`. */
@Injectable({ providedIn: 'root' })
export class LanguageService {
  private readonly transloco = inject(TranslocoService);
  private readonly document = inject(DOCUMENT);

  /** The language in use. */
  readonly current = signal<Language>('nb');

  /** Applies the starting language; called once at start-up. */
  init(): void {
    let saved: string | null = null;
    try {
      saved = localStorage.getItem(STORAGE_KEY);
    } catch {
      // Storage can be unavailable (private mode); the browser language is used instead.
    }
    this.apply(pickLanguage(saved, navigator.languages ?? [navigator.language]));
  }

  /**
   * Switches language and remembers it.
   * @param language `nb` or `en`; anything else is ignored.
   */
  use(language: string): void {
    if (language !== 'nb' && language !== 'en') return;
    try {
      localStorage.setItem(STORAGE_KEY, language);
    } catch {
      // Not remembered, but still applied.
    }
    this.apply(language);
  }

  private apply(language: Language): void {
    this.current.set(language);
    this.transloco.setActiveLang(language);
    this.document.documentElement.lang = language;
  }
}
