import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { AirQuality, WeatherAlert } from './widget-data';

/** Kinds of warning with their own name; others are called simply «weather warning». */
export const KNOWN_ALERTS = ['wind', 'gale', 'snow', 'blowingSnow', 'rain', 'rainFlood', 'flood', 'ice', 'icing', 'lightning', 'forestFire',
  'stormSurge', 'avalanches', 'landslide', 'polarLow'] as const;

/**
 * The weather widget's warning line: MET's warnings with their colour and name, then air quality when it is not low.
 * Colour is never the only sign: each warning has a mark and its name, and air quality its class in words. Nothing is
 * shown on an ordinary day, so the line costs no space then.
 */
@Component({
  selector: 'nsw-weather-alerts',
  imports: [TranslocoPipe],
  template: `
    @if (shown().length || airShown()) {
      <ul class="alerts">
        @for (a of shown(); track a.event + a.color) {
          <li class="alert" [class]="a.color">
            <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 3 2 20h20L12 3zM12 10v4M12 17v.5" /></svg>
            <span>{{ alertName(a.event) | transloco }}@if (a.endsUtc) { <small> · {{ 'widgets.alerts.until' | transloco: { time: when(a.endsUtc) } }}</small> }</span>
          </li>
        }
        @if (airShown(); as air) {
          <li class="air" [class]="air.level">
            <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 8h11a3 3 0 1 0-3-3M3 12h16a3 3 0 1 1-3 3M3 16h7" /></svg>
            <span>{{ ('widgets.air.' + (air.later ? 'later' : 'now')) | transloco: { level: ('widgets.air.levels.' + air.level | transloco), time: when(air.peakUtc) } }}</span>
          </li>
        }
      </ul>
    }
  `,
  styles: `
    .alerts { list-style: none; margin: 0; padding: 0; display: flex; flex-wrap: wrap; gap: 0.35em 0.5em; font-size: 0.8em; }
    li { display: inline-flex; align-items: center; gap: 0.35em; padding: 0.15em 0.6em 0.15em 0.4em; border-radius: 999px;
      background: color-mix(in srgb, var(--tone) 22%, transparent); box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--tone) 60%, transparent); }
    svg { width: 1.2em; height: 1.2em; flex: none; fill: none; stroke: var(--tone); stroke-width: 2; stroke-linecap: round; stroke-linejoin: round; }
    small { opacity: 0.75; font-size: 0.9em; }
    .yellow, .moderate { --tone: var(--ns-weather); }
    .orange, .high { --tone: var(--ns-orange); }
    .red, .veryHigh { --tone: var(--ns-coral); }
    .red { font-weight: 700; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WeatherAlerts {
  /** The warnings, most serious first. */
  readonly alerts = input<WeatherAlert[] | null | undefined>(null);

  /** Air quality, if known. */
  readonly air = input<AirQuality | null | undefined>(null);

  /** How many warnings fit. */
  readonly max = input(2);

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language tag, such as `nb-NO`. */
  readonly localeTag = input('nb-NO');

  /** The warnings that fit. */
  protected readonly shown = computed(() => (this.alerts() ?? []).slice(0, this.max()));

  /**
   * Air quality, only when it is or will be worse than low: the level now, or the worst coming level and when it
   * starts if the air is fine now. The colour follows the level named.
   */
  protected readonly airShown = computed(() => {
    const air = this.air();
    if (!air || air.peak === 'low') return null;
    const later = air.now === 'low';
    return { level: later ? air.peak : air.now, later, peakUtc: air.peakUtc };
  });

  private readonly format = computed(() =>
    new Intl.DateTimeFormat(this.localeTag(), { weekday: 'short', hour: '2-digit', minute: '2-digit', timeZone: this.timeZone() ?? undefined }));

  /**
   * The translation key for a kind of warning.
   * @param event MET's kind.
   * @returns The key.
   */
  protected alertName(event: string): string {
    return (KNOWN_ALERTS as readonly string[]).includes(event) ? `widgets.alerts.events.${event}` : 'widgets.alerts.events.other';
  }

  /**
   * A short day and time.
   * @param time UTC time.
   * @returns For example «fre. 06:00».
   */
  protected when(time: string): string {
    return this.format().format(new Date(time));
  }
}
