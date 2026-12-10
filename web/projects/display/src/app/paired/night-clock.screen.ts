import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { BurnIn } from '../core/burn-in';
import { DisplayStateService } from '../core/display-state.service';

/**
 * The display at night when set to «only a dim clock»: a quiet clock and date on black, dim enough for a bedroom or a
 * hall, moved now and then against burn-in. The board comes back by itself when night ends.
 */
@Component({
  selector: 'nsd-night-clock',
  template: `
    <main class="night" [style.transform]="burnIn.transform()">
      <p class="time">{{ time() }}</p>
      <p class="date">{{ date() }}</p>
    </main>
  `,
  styles: `
    :host { display: block; height: 100%; background: var(--ns-night); }
    .night { height: 100%; display: grid; place-content: center; justify-items: center; font-family: var(--ns-font);
      color: color-mix(in srgb, var(--ns-night-ink) 38%, var(--ns-night)); }
    p { margin: 0; }
    .time { font-size: clamp(56px, 20vmin, 260px); font-weight: 700; line-height: 1; font-variant-numeric: tabular-nums; }
    .date { margin-top: 0.4em; font-size: clamp(16px, 3.4vmin, 40px); color: color-mix(in srgb, var(--ns-night-ink) 26%, var(--ns-night)); }
    .date::first-letter { text-transform: uppercase; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NightClock {
  /** The burn-in offset: the night clock stands for hours. */
  protected readonly burnIn = inject(BurnIn);

  private readonly state = inject(DisplayStateService);
  private readonly now = signal(new Date());
  private readonly locale = computed(() => (this.state.device()?.locale === 'en' ? 'en-GB' : 'nb-NO'));
  private readonly timeZone = computed(() => this.state.device()?.timeZone ?? undefined);

  /** Hours and minutes. */
  protected readonly time = computed(() =>
    new Intl.DateTimeFormat(this.locale(), { hour: '2-digit', minute: '2-digit', timeZone: this.timeZone() }).format(this.now()));

  /** Weekday and date. */
  protected readonly date = computed(() =>
    new Intl.DateTimeFormat(this.locale(), { weekday: 'long', day: 'numeric', month: 'long', timeZone: this.timeZone() }).format(this.now()));

  constructor() {
    const tick = setInterval(() => this.now.set(new Date()), 10_000);
    inject(DestroyRef).onDestroy(() => clearInterval(tick));
  }
}
