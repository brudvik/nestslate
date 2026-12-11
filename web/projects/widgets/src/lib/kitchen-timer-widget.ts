import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { KitchenTimers } from './kitchen-timers';

/** Minutes a timer's quick-start buttons can have, chosen in Studio. */
export const TIMER_PRESETS = [1, 2, 3, 5, 8, 10, 12, 15, 20, 30, 45, 60] as const;

/** The quick-start buttons a new timer widget gets. */
export const DEFAULT_TIMER_PRESETS = [3, 5, 10, 15];

/** The most quick-start buttons on one timer. */
export const MAX_TIMER_PRESETS = 6;

/**
 * The presets set on a widget, in order, or the defaults.
 * @param value The `presets` setting.
 * @returns The minutes.
 */
export function timerPresets(value: unknown): number[] {
  if (!Array.isArray(value)) return DEFAULT_TIMER_PRESETS;
  const known = new Set<number>(TIMER_PRESETS);
  const chosen = value.filter((m): m is number => typeof m === 'number' && known.has(m));
  return chosen.length ? [...new Set(chosen)].slice(0, MAX_TIMER_PRESETS) : DEFAULT_TIMER_PRESETS;
}

/**
 * Formats time left as m:ss, or h:mm:ss past an hour.
 * @param ms Milliseconds.
 * @returns The text.
 */
export function timerText(ms: number): string {
  const total = Math.ceil(ms / 1000);
  const [h, m, s] = [Math.floor(total / 3600), Math.floor((total % 3600) / 60), total % 60];
  const pad = (n: number) => String(n).padStart(2, '0');
  return h ? `${h}:${pad(m)}:${pad(s)}` : `${m}:${pad(s)}`;
}

/**
 * The kitchen timer: tap a preset to start, add a minute, pause or stop. When the time is up the tile flashes and the
 * screen beeps for a minute, or until someone taps «Done». Made for touch screens; it runs on the screen alone.
 */
@Component({
  selector: 'nsw-kitchen-timer-widget',
  imports: [TranslocoPipe],
  template: `
    @let s = state();
    <div class="timer" [class.ringing]="s.ringingSince !== null">
      @if (label()) { <p class="label">{{ label() }}</p> }
      @if (s.ringingSince !== null) {
        <button type="button" class="done" (click)="timers.stop(id())">{{ 'widgets.timerUi.done' | transloco }}</button>
      } @else {
        <p class="time" [class.idle]="left() === null" aria-live="off">{{ text() }}</p>
        <div class="buttons">
          @if (left() === null) {
            @for (m of presets(); track m) {
              <button type="button" (click)="timers.start(id(), m * 60_000)">{{ 'widgets.timerUi.minutes' | transloco: { n: m } }}</button>
            }
          } @else {
            <button type="button" (click)="timers.start(id(), 60_000)">{{ 'widgets.timerUi.addMinute' | transloco }}</button>
            <button type="button" (click)="timers.toggle(id())">{{ (s.pausedLeft !== null ? 'widgets.timerUi.resume' : 'widgets.timerUi.pause') | transloco }}</button>
            <button type="button" class="stop" (click)="timers.stop(id())">{{ 'widgets.timerUi.stop' | transloco }}</button>
          }
        </div>
      }
    </div>
  `,
  styles: `
    :host { display: block; height: 100%; }
    .timer { height: 100%; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 0.4em; border-radius: 0.6em; }
    .label { margin: 0; font-weight: 700; opacity: 0.8; }
    .time { margin: 0; font-size: 2.6em; font-weight: 800; font-variant-numeric: tabular-nums; line-height: 1; }
    .time.idle { opacity: 0.35; }
    .buttons { display: flex; flex-wrap: wrap; justify-content: center; gap: 0.4em; }
    button { min-width: 3.4em; min-height: 2.4em; padding: 0 0.8em; border: 0; border-radius: 0.6em; font: inherit; font-weight: 700; cursor: pointer;
      color: var(--ns-dark-text); background: color-mix(in srgb, var(--ns-dark-text) 12%, transparent); }
    button:focus-visible { outline: 2px solid var(--ns-coral); outline-offset: 2px; }
    button.stop { background: color-mix(in srgb, var(--ns-coral) 35%, transparent); }
    .ringing { animation: flash 1s steps(2, jump-none) infinite; }
    .done { font-size: 1.6em; min-height: 2.6em; padding: 0 1.4em; background: var(--ns-coral); color: var(--ns-white); }
    @keyframes flash { from { background: color-mix(in srgb, var(--ns-coral) 45%, transparent); } to { background: transparent; } }
    @media (prefers-reduced-motion: reduce) { .ringing { animation: none; background: color-mix(in srgb, var(--ns-coral) 35%, transparent); } }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class KitchenTimerWidget {
  /** The widget, whose id keys the timer. */
  readonly id = input.required<string>();

  /** Its settings: `presets` (minutes) and `label`. */
  readonly settings = input<Record<string, unknown>>({});

  /** The timers, read by the template. */
  protected readonly timers = inject(KitchenTimers);

  /** The timer's state. */
  protected readonly state = computed(() => this.timers.state(this.id()));

  /** Milliseconds left, or `null` when idle. */
  protected readonly left = computed(() => {
    this.timers.now();
    return this.timers.left(this.id());
  });

  /** The time shown. */
  protected readonly text = computed(() => timerText(this.left() ?? this.presets()[0] * 60_000));

  /** The quick-start buttons. */
  protected readonly presets = computed(() => timerPresets(this.settings()['presets']));

  /** The name shown above, such as «Egg». */
  protected readonly label = computed(() => {
    const value = this.settings()['label'];
    return typeof value === 'string' ? value.slice(0, 40) : '';
  });
}
