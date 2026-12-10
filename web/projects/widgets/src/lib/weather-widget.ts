import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { WeatherData, localeTag, wholeNumber } from './widget-data';
import { weatherSymbol } from './weather-symbol';

/**
 * The weather widget (data from MET Norway, shown as Yr): temperature and weather now, then the next hours when the
 * tile is wide enough and the next days when it is tall enough. MET's terms require the credit, so it is always
 * shown. Temperatures are rounded; text scales with the tile.
 */
@Component({
  selector: 'nsw-weather-widget',
  imports: [TranslocoPipe],
  template: `
    @let w = data();
    <div class="weather">
      <div class="now">
        <span class="icon" aria-hidden="true">{{ symbol(w.now.symbol).icon }}</span>
        <span class="temp" [class.cold]="w.now.temperature < 0">{{ round(w.now.temperature) }}°</span>
        @if (w.sun && width() >= 4 && height() >= 2) {
          <span class="sun">
            @if (w.sun.polar) {
              {{ (w.sun.polar === 'night' ? 'widgets.polarNight' : 'widgets.midnightSun') | transloco }}
            } @else {
              @if (w.sun.rise) {
                <span class="sunpart" [attr.aria-label]="('widgets.sunrise' | transloco) + ' ' + clock(w.sun.rise)">
                  <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 19h18M6.5 19a5.5 5.5 0 0 1 11 0M12 3v7M9 6l3-3 3 3" /></svg>{{ clock(w.sun.rise) }}
                </span>
              }
              @if (w.sun.set) {
                <span class="sunpart" [attr.aria-label]="('widgets.sunset' | transloco) + ' ' + clock(w.sun.set)">
                  <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 19h18M6.5 19a5.5 5.5 0 0 1 11 0M12 3v7M9 7l3 3 3-3" /></svg>{{ clock(w.sun.set) }}
                </span>
              }
            }
          </span>
        }
        <span class="words">
          {{ symbol(w.now.symbol).key | transloco }}
          @if (placeName()) { <span class="place">· {{ placeName() }}</span> }
        </span>
      </div>
      @if (width() >= 4 && height() >= 2) {
        <ol class="hours">
          @for (h of w.hours.slice(0, width() >= 6 ? 6 : 3); track h.time) {
            <li><span class="label">{{ hour(h.time) }}</span><span aria-hidden="true">{{ symbol(h.symbol).icon }}</span>
              <span [class.cold]="h.temperature < 0">{{ round(h.temperature) }}°</span></li>
          }
        </ol>
      }
      @if (height() >= 3) {
        <ol class="days">
          @for (d of w.days; track d.date) {
            <li><span class="label">{{ weekday(d.date) }}</span><span class="symbol" aria-hidden="true">{{ symbol(d.symbol).icon }}</span>
              <span class="min" [class.cold]="d.min < 0">{{ round(d.min) }}°</span><span class="max" [class.cold]="d.max < 0">{{ round(d.max) }}°</span></li>
          }
        </ol>
      }
      <small class="credit">{{ (height() === 1 ? 'widgets.weatherCreditShort' : 'widgets.weatherCredit') | transloco }}</small>
    </div>
  `,
  styles: `
    :host { display: block; height: 100%; container-type: size; }
    .weather { height: 100%; display: flex; flex-direction: column; gap: 0.6em; }
    .now { display: flex; align-items: center; gap: 0.3em; flex-wrap: wrap; }
    .icon { font-size: min(22cqw, 40cqh); line-height: 1; }
    .temp { font-size: min(22cqw, 40cqh); font-weight: 800; line-height: 1; font-variant-numeric: tabular-nums; }
    .cold { color: var(--ns-calendar); }
    .sun { margin-left: auto; align-self: flex-start; display: flex; gap: 0.8em; font-size: 0.8em; font-variant-numeric: tabular-nums;
      color: color-mix(in srgb, var(--ns-dark-text) 75%, transparent); }
    .sunpart { display: inline-flex; align-items: center; gap: 0.3em; }
    .sun svg { width: 1.3em; height: 1.3em; fill: none; stroke: var(--ns-weather); stroke-width: 1.6; stroke-linecap: round; stroke-linejoin: round; }
    .words { flex-basis: 100%; color: color-mix(in srgb, var(--ns-dark-text) 78%, transparent); }
    .place { opacity: 0.8; }
    ol { list-style: none; margin: 0; padding: 0; display: flex; gap: 0.5em; }
    .hours li { flex: 1; display: grid; justify-items: center; gap: 0.1em; font-variant-numeric: tabular-nums; }
    /* One grid for all days (subgrid): weekday, symbol, lowest and highest each in their own column, numbers right-aligned. */
    .days { display: grid; grid-template-columns: minmax(0, 1fr) auto 4ch 4ch; column-gap: 0.8em; row-gap: 0.25em; }
    .days li { grid-column: 1 / -1; display: grid; grid-template-columns: subgrid; align-items: center; }
    .days .symbol { justify-self: center; }
    .min, .max { text-align: right; font-variant-numeric: tabular-nums; }
    .min { color: color-mix(in srgb, var(--ns-dark-text) 60%, transparent); }
    .max { font-weight: 700; }
    .min.cold, .max.cold { color: var(--ns-calendar); }
    .min.cold { opacity: 0.75; }
    .label { color: color-mix(in srgb, var(--ns-dark-text) 65%, transparent); }
    .label::first-letter { text-transform: uppercase; }
    .credit { margin-top: auto; padding-top: 0.5em; font-size: 0.55em; opacity: 0.45; }
    :host(.compact) .weather { flex-direction: row; align-items: center; gap: 0.6em; }
    :host(.compact) .now { flex: 1; min-width: 0; flex-wrap: nowrap; }
    :host(.compact) .icon, :host(.compact) .temp { font-size: min(16cqw, 72cqh); }
    :host(.compact) .words { flex-basis: auto; min-width: 0; margin-left: 0.3em; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font-size: 0.85em; }
    :host(.compact) .credit { margin: 0; padding: 0; align-self: flex-end; white-space: nowrap; }
  `,
  host: { '[class.compact]': 'height() === 1' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WeatherWidget {
  /** The forecast. */
  readonly data = input.required<WeatherData>();

  /** The place name chosen in Studio. */
  readonly placeName = input<string | null | undefined>(null);

  /** Tile width in columns: hours appear from 4. */
  readonly width = input(3);

  /** Tile height in rows: days appear from 3. */
  readonly height = input(2);

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  private readonly hourFormat = computed(() =>
    new Intl.DateTimeFormat(localeTag(this.locale()), { hour: '2-digit', timeZone: this.timeZone() ?? undefined }));

  private readonly clockFormat = computed(() =>
    new Intl.DateTimeFormat(localeTag(this.locale()), { hour: '2-digit', minute: '2-digit', timeZone: this.timeZone() ?? undefined }));

  private readonly dayFormat = computed(() =>
    new Intl.DateTimeFormat(localeTag(this.locale()), { weekday: 'short', timeZone: 'UTC' }));

  /** The emoji and key for a symbol code. */
  protected readonly symbol = weatherSymbol;

  /**
   * A temperature without decimals, never «-0», written in the family's language.
   * @param value Degrees.
   * @returns The rounded value as text.
   */
  protected round(value: number): string {
    return wholeNumber(value, this.locale());
  }

  /**
   * The hour of a time step.
   * @param time UTC time.
   * @returns For example «14».
   */
  protected hour(time: string): string {
    return this.hourFormat().format(new Date(time));
  }

  /**
   * A time of day, such as sunrise.
   * @param time UTC time.
   * @returns For example «09:05».
   */
  protected clock(time: string): string {
    return this.clockFormat().format(new Date(time));
  }

  /**
   * The short weekday of a date.
   * @param date `yyyy-MM-dd`.
   * @returns For example «tor.».
   */
  protected weekday(date: string): string {
    return this.dayFormat().format(new Date(`${date}T12:00:00Z`));
  }
}
