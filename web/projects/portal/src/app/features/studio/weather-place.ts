import { ChangeDetectionStrategy, Component, DestroyRef, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { Place, SourcesApi } from '../../core/sources/sources-api';

/** What the weather widget stores about its place. */
export interface ChosenPlace {
  /** Name shown on the widget. */
  placeName: string;
  /** Latitude. */
  latitude: number;
  /** Longitude. */
  longitude: number;
}

/**
 * Picks the weather widget's place by name: the text is searched in Kartverket's place-name register (through the
 * API) after a short pause in typing, and choosing a result stores its name and position. No coordinates to type.
 */
@Component({
  selector: 'ns-weather-place',
  imports: [FormsModule, TranslocoDirective],
  template: `
    <div class="place" *transloco="let t">
      <label for="weather-place">{{ t('studio.weather.place') }}</label>
      @if (current(); as name) {
        <p class="current">{{ t('studio.weather.chosen', { name }) }}</p>
      }
      <input id="weather-place" type="search" autocomplete="off" [placeholder]="t('studio.weather.search')"
        [ngModel]="query()" (ngModelChange)="type($event)" />
      @if (results().length) {
        <ul role="listbox" [attr.aria-label]="t('studio.weather.results')">
          @for (p of results(); track $index) {
            <li><button type="button" (click)="choose(p)"><strong>{{ p.name }}</strong>
              <small>{{ p.type }}@if (p.municipality) { · {{ p.municipality }} }</small></button></li>
          }
        </ul>
      } @else if (searched() && query().trim().length >= 2) {
        <small class="muted">{{ t('studio.weather.none') }}</small>
      }
      @if (error(); as key) {
        <small class="problem" role="alert">{{ t(key) }}</small>
      }
      @if (!enabled()) {
        <small class="muted">{{ t('widgets.status.weather_off') }}</small>
      }
    </div>
  `,
  styles: `
    .place { display: flex; flex-direction: column; gap: 6px; }
    .current { margin: 0; font-weight: 600; }
    ul { list-style: none; margin: 0; padding: 0; border: 1px solid var(--ns-line); border-radius: var(--ns-radius-small); }
    li + li { border-top: 1px solid var(--ns-line); }
    li button { width: 100%; display: flex; flex-direction: column; align-items: flex-start; padding: 8px 10px; border: 0;
      background: none; color: inherit; font: inherit; text-align: left; cursor: pointer; }
    li button:hover, li button:focus-visible { background: var(--ns-primary-soft); }
    small, .muted { color: var(--ns-muted); }
    .problem { color: var(--ns-danger); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WeatherPlace {
  private readonly api = inject(SourcesApi);
  private timer: ReturnType<typeof setTimeout> | null = null;

  /** The name of the place chosen now, if any. */
  readonly current = input<string | null>(null);

  /** Whether the site administrator has turned weather on. */
  readonly enabled = input(true);

  /** Emitted with the chosen place. */
  readonly chosen = output<ChosenPlace>();

  /** The search text. */
  protected readonly query = signal('');

  /** The places found. */
  protected readonly results = signal<Place[]>([]);

  /** Whether a search has answered for the current text. */
  protected readonly searched = signal(false);

  /** Translation key of a failed search, or `null`. */
  protected readonly error = signal<string | null>(null);

  constructor() {
    inject(DestroyRef).onDestroy(() => this.timer && clearTimeout(this.timer));
  }

  /**
   * Remembers the text and searches after a pause in typing.
   * @param text What was typed.
   */
  protected type(text: string): void {
    this.query.set(text);
    this.searched.set(false);
    if (this.timer) clearTimeout(this.timer);
    if (text.trim().length < 2) {
      this.results.set([]);
      return;
    }
    this.timer = setTimeout(() => void this.search(text.trim()), 350);
  }

  /**
   * Chooses a place and clears the search.
   * @param p The place.
   */
  protected choose(p: Place): void {
    this.chosen.emit({ placeName: p.name, latitude: p.latitude, longitude: p.longitude });
    this.query.set('');
    this.results.set([]);
  }

  private async search(text: string): Promise<void> {
    this.error.set(null);
    try {
      const places = await this.api.places(text);
      if (this.query().trim() !== text) return; // the person typed on; a newer search follows
      this.results.set(places);
      this.searched.set(true);
    } catch (e) {
      this.error.set(errorKey(e));
    }
  }
}
