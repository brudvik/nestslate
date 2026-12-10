import { Pipe, PipeTransform, inject } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import { localeTag } from 'widgets';

/** The date styles used in the portal. */
export type LocalDateStyle = 'short' | 'medium' | 'mediumDate' | 'shortTime';

const STYLES: Record<LocalDateStyle, Intl.DateTimeFormatOptions> = {
  short: { dateStyle: 'short', timeStyle: 'short' },
  medium: { dateStyle: 'medium', timeStyle: 'short' },
  mediumDate: { dateStyle: 'medium' },
  shortTime: { timeStyle: 'short' },
};

/**
 * Formats a date in the language chosen in the portal (Norwegian `10.12.2026, 16:36`, English `10/12/2026, 16:36`),
 * the same tags the widgets use. Angular's `date` pipe would follow the build's single locale (US English) instead.
 * Impure, so a change of language shows at once; the formatters are cheap and cached by the browser.
 */
@Pipe({ name: 'localDate', pure: false })
export class LocalDatePipe implements PipeTransform {
  private readonly transloco = inject(TranslocoService);

  /**
   * @param value An ISO date string, a `Date` or nothing.
   * @param style How much to show.
   * @returns The formatted date, or an empty string for nothing.
   */
  transform(value: string | Date | null | undefined, style: LocalDateStyle = 'medium'): string {
    if (value === null || value === undefined || value === '') return '';
    const date = value instanceof Date ? value : new Date(value);
    if (Number.isNaN(date.getTime())) return '';
    return new Intl.DateTimeFormat(localeTag(this.transloco.getActiveLang()), STYLES[style]).format(date);
  }
}
