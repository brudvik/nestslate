import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { LANGUAGES, LanguageService } from '../core/i18n/language.service';

/** Switches between Norwegian and English; the choice is remembered in this browser. */
@Component({
  selector: 'ns-language-picker',
  imports: [TranslocoDirective],
  template: `
    <div class="picker" role="group" *transloco="let t" [attr.aria-label]="t('language.label')">
      @for (lang of languages; track lang) {
        <button type="button" [attr.aria-pressed]="language.current() === lang" (click)="language.use(lang)">
          {{ t('language.' + lang) }}
        </button>
      }
    </div>
  `,
  styles: `
    .picker { display: inline-flex; gap: 4px; padding: 3px; border-radius: 999px; background: var(--ns-surface); }
    button { min-height: 36px; padding: 0 12px; border: 0; border-radius: 999px; background: none; color: var(--ns-muted);
      font: 600 14px var(--ns-font); cursor: pointer; }
    button[aria-pressed='true'] { background: var(--ns-primary); color: var(--ns-primary-ink); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LanguagePicker {
  /** The language service, read by the template. */
  protected readonly language = inject(LanguageService);

  /** The languages offered. */
  protected readonly languages = LANGUAGES;
}
