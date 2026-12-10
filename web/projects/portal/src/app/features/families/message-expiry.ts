import { ChangeDetectionStrategy, Component, computed, effect, inject, model, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';

/** How long a new message holds. */
export type ExpiryChoice = 'none' | '1h' | '2h' | '4h' | 'today' | 'custom';

/** Days ahead the custom end can be chosen from. */
const CUSTOM_DAYS = 14;

/**
 * When a message ends, or `null`: whole hours from now, the end of today, or a chosen day and half hour, all in the
 * browser's own time. Pure, so it is easy to test.
 * @param choice The choice.
 * @param now The current time.
 * @param day For a custom end, the day as `yyyy-MM-dd` (local).
 * @param time For a custom end, the time as `HH:mm` (local).
 * @returns The end, or `null` to keep the message until removed.
 */
export function expiryOf(choice: ExpiryChoice, now: Date, day = '', time = ''): Date | null {
  switch (choice) {
    case 'none':
      return null;
    case 'today':
      return new Date(now.getFullYear(), now.getMonth(), now.getDate(), 23, 59);
    case 'custom': {
      const [y, m, d] = day.split('-').map(Number);
      const [h, min] = time.split(':').map(Number);
      return y && m && d && !isNaN(h) && !isNaN(min) ? new Date(y, m - 1, d, h, min) : null;
    }
    default:
      return new Date(now.getTime() + parseInt(choice, 10) * 3_600_000);
  }
}

/**
 * Chooses how long a new message holds: until removed, a few hours, the rest of today, or until a chosen day and time.
 * Day and time are lists rather than the browser's date and time inputs, so they read the same in every language
 * (never AM/PM). After its end a message shows as passed on the screens and is removed a day later.
 */
@Component({
  selector: 'ns-message-expiry',
  imports: [FormsModule, TranslocoDirective],
  template: `
    <ng-container *transloco="let t">
      <div>
        <label for="message-expiry">{{ t('messages.holds') }}</label>
        <select id="message-expiry" name="expiry" [ngModel]="choice()" (ngModelChange)="choice.set($event)">
          @for (c of choices; track c) { <option [value]="c">{{ t('messages.expiry.' + c) }}</option> }
        </select>
      </div>
      @if (choice() === 'custom') {
        <div class="custom">
          <div>
            <label for="message-expiry-day">{{ t('messages.untilDay') }}</label>
            <select id="message-expiry-day" name="expiryDay" [ngModel]="day()" (ngModelChange)="day.set($event)">
              @for (d of days(); track d.value) { <option [value]="d.value">{{ d.label }}</option> }
            </select>
          </div>
          <div>
            <label for="message-expiry-time">{{ t('messages.untilTime') }}</label>
            <select id="message-expiry-time" name="expiryTime" [ngModel]="time()" (ngModelChange)="time.set($event)">
              @for (time of times; track time) { <option [value]="time">{{ time }}</option> }
            </select>
          </div>
        </div>
        @if (!valid()) { <p class="ns-error" role="alert">{{ t('messages.pastEnd') }}</p> }
      }
    </ng-container>
  `,
  styles: `
    :host { display: grid; gap: 12px; }
    .custom { display: grid; grid-template-columns: 1fr 7rem; gap: 10px; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MessageExpiry {
  private readonly transloco = inject(TranslocoService);

  /** The chosen end, `null` to keep it until removed; set by this picker, read by the form. */
  readonly end = model<Date | null>(null);

  /** Whether the chosen end is in the future; read by the form to allow posting. */
  readonly valid = computed(() => this.choice() !== 'custom' || (this.chosen()?.getTime() ?? 0) > Date.now());

  /** The choices offered. */
  protected readonly choices: readonly ExpiryChoice[] = ['none', '1h', '2h', '4h', 'today', 'custom'];

  /** The current choice. */
  protected readonly choice = signal<ExpiryChoice>('none');

  /** Custom day, `yyyy-MM-dd`: that of the suggested end. */
  protected readonly day = signal(localDay(suggestedEnd(new Date())));

  /** Custom time, `HH:mm`: the first whole hour at least an hour ahead, so the suggestion is never in the past. */
  protected readonly time = signal(clock(suggestedEnd(new Date())));

  /** Half hours to choose from, 24-hour. */
  protected readonly times = Array.from({ length: 48 }, (_, i) => `${String(Math.floor(i / 2)).padStart(2, '0')}:${i % 2 ? '30' : '00'}`);

  private readonly lang = signal(this.transloco.getActiveLang());

  /** Today and the next two weeks, named in the portal's language. */
  protected readonly days = computed(() => {
    const format = new Intl.DateTimeFormat(this.lang() === 'en' ? 'en-GB' : 'nb-NO', { weekday: 'long', day: 'numeric', month: 'short' });
    const today = new Date();
    return Array.from({ length: CUSTOM_DAYS }, (_, i) => {
      const d = new Date(today.getFullYear(), today.getMonth(), today.getDate() + i);
      return { value: localDay(d), label: format.format(d) };
    });
  });

  private readonly chosen = computed(() => expiryOf(this.choice(), new Date(), this.day(), this.time()));

  constructor() {
    this.transloco.langChanges$.subscribe((l) => this.lang.set(l));
    effect(() => this.end.set(this.chosen()));
  }

  /** Back to «until removed», after a message is posted. */
  reset(): void {
    this.choice.set('none');
  }
}

/**
 * The suggested custom end: the first whole hour at least an hour from now (tomorrow, late in the evening).
 * @param now The current time.
 * @returns The end.
 */
export function suggestedEnd(now: Date): Date {
  const end = new Date(now.getTime() + 3_600_000);
  if (end.getMinutes() || end.getSeconds() || end.getMilliseconds()) end.setHours(end.getHours() + 1, 0, 0, 0);
  return end;
}

/**
 * A local time as `HH:mm`.
 * @param d The time.
 * @returns The text.
 */
function clock(d: Date): string {
  return `${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`;
}

/**
 * A local date as `yyyy-MM-dd`.
 * @param d The date.
 * @returns The text.
 */
function localDay(d: Date): string {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}
