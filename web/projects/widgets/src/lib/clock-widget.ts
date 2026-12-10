import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, signal } from '@angular/core';

/**
 * The clock widget: time and, optionally, the date, in the family's time zone and language. The text scales with the
 * widget (container query units), so it fills a 2×2 tile and a full screen alike.
 */
@Component({
  selector: 'nsw-clock-widget',
  template: `
    <div class="clock">
      <span class="time">{{ time() }}</span>
      @if (settings()['showDate'] !== false) {
        <span class="date">{{ date() }}</span>
      }
    </div>
  `,
  styles: `
    :host { display: block; height: 100%; container-type: size; }
    .clock { height: 100%; display: grid; place-content: center; justify-items: center; text-align: center; }
    .time { font-size: min(34cqw, 60cqh); font-weight: 800; line-height: 1; font-variant-numeric: tabular-nums; }
    .date { margin-top: 0.4em; font-size: min(8cqw, 14cqh); color: color-mix(in srgb, var(--ns-dark-text) 72%, transparent); }
    /* A wide, low tile (one row): time and date side by side. */
    @container (min-aspect-ratio: 5 / 2) {
      .clock { grid-auto-flow: column; align-items: baseline; gap: 0.5em; }
      .time { font-size: min(22cqw, 72cqh); }
      .date { margin: 0; font-size: min(6cqw, 24cqh); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ClockWidget {
  /** The widget's settings: `showSeconds` (default off) and `showDate` (default on). */
  readonly settings = input<Record<string, unknown>>({});

  /** IANA time zone, for example `Europe/Oslo`; the browser's when empty. */
  readonly timeZone = input<string | null | undefined>(null);

  /** `nb` or `en`. */
  readonly locale = input<string | null | undefined>('nb');

  private readonly now = signal(new Date());

  private readonly tag = computed(() => (this.locale() === 'en' ? 'en-GB' : 'nb-NO'));

  /** Hours and minutes (and seconds when chosen). */
  protected readonly time = computed(() => new Intl.DateTimeFormat(this.tag(), {
    hour: '2-digit', minute: '2-digit', second: this.settings()['showSeconds'] === true ? '2-digit' : undefined,
    timeZone: this.timeZone() ?? undefined,
  }).format(this.now()));

  /** Weekday and date. */
  protected readonly date = computed(() => new Intl.DateTimeFormat(this.tag(), {
    weekday: 'long', day: 'numeric', month: 'long', timeZone: this.timeZone() ?? undefined,
  }).format(this.now()));

  constructor() {
    const tick = setInterval(() => this.now.set(new Date()), 1000);
    inject(DestroyRef).onDestroy(() => clearInterval(tick));
  }
}
