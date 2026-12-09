import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import { BurnIn } from '../core/burn-in';
import { DisplayStateService } from '../core/display-state.service';

/**
 * A connected display before it has a board: the family's name, a large clock in the family's time zone and a hint
 * to choose a board in NestSlate Studio. The board itself replaces this when Studio exists.
 */
@Component({
  selector: 'nsd-paired-screen',
  imports: [TranslocoDirective],
  template: `
    <main class="paired" [style.transform]="burnIn.transform()" *transloco="let t">
      <header>
        <img src="brand/nestslate-logo-horizontal-dark.svg" alt="NestSlate" class="logo" />
        <span>{{ t('paired.device', { name: state.device()?.deviceName }) }}</span>
      </header>
      <section class="center">
        <p class="family">{{ state.device()?.familyName }}</p>
        <p class="time">{{ time() }}</p>
        <p class="date">{{ date() }}</p>
      </section>
      <footer>
        <p>{{ t('paired.noBoard') }}</p>
        @if (state.stale()) {
          <p class="stale" role="status">{{ t('paired.offline') }}</p>
        }
      </footer>
    </main>
  `,
  styles: `
    .paired { height: 100%; display: grid; grid-template-rows: auto 1fr auto; padding: 5vmin 6vmin; gap: 3vmin;
      background: radial-gradient(circle at 15% 90%, color-mix(in srgb, var(--ns-indigo) 32%, transparent), transparent 55%), var(--ns-night);
      color: var(--ns-night-ink); font-family: var(--ns-font); }
    header { display: flex; justify-content: space-between; align-items: center; gap: 3vmin; color: var(--ns-night-muted);
      font-size: clamp(14px, 2.2vmin, 26px); }
    .logo { width: min(26vmin, 260px); height: auto; }
    .center { display: grid; place-content: center; justify-items: center; text-align: center; }
    .center p { margin: 0; }
    .family { font-size: clamp(22px, 4.4vmin, 56px); font-weight: 600; color: var(--ns-night-muted); }
    .time { font-size: clamp(64px, 22vmin, 280px); font-weight: 800; line-height: 1; font-variant-numeric: tabular-nums; }
    .date { font-size: clamp(20px, 4vmin, 48px); color: var(--ns-night-muted); }
    footer { text-align: center; font-size: clamp(14px, 2.4vmin, 28px); color: var(--ns-night-muted); }
    footer p { margin: 0.4em 0 0; }
    .stale { color: var(--ns-dark-accent); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PairedScreen {
  /** The display's state, read by the template. */
  protected readonly state = inject(DisplayStateService);

  /** The burn-in offset: this screen can stand for days before a board is chosen. */
  protected readonly burnIn = inject(BurnIn);

  /** The current moment, ticking every second. */
  private readonly now = signal(new Date());

  private readonly locale = computed(() => (this.state.device()?.locale === 'en' ? 'en-GB' : 'nb-NO'));

  private readonly timeZone = computed(() => this.state.device()?.timeZone ?? undefined);

  /** Hours and minutes in the family's time zone. */
  protected readonly time = computed(() =>
    new Intl.DateTimeFormat(this.locale(), { hour: '2-digit', minute: '2-digit', timeZone: this.timeZone() }).format(this.now()));

  /** Weekday and date in the family's language. */
  protected readonly date = computed(() =>
    new Intl.DateTimeFormat(this.locale(), { weekday: 'long', day: 'numeric', month: 'long', timeZone: this.timeZone() }).format(this.now()));

  constructor() {
    const tick = setInterval(() => this.now.set(new Date()), 1000);
    inject(DestroyRef).onDestroy(() => clearInterval(tick));
  }
}
