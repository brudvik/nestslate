import { ChangeDetectionStrategy, Component, DestroyRef, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { SourcesApi, Stop } from '../../core/sources/sources-api';

/** What the transit widget stores about its stop. */
export interface ChosenStop {
  /** National stop id. */
  stopPlaceId: string;
  /** Name shown in Studio. */
  stopName: string;
}

/**
 * Picks the transit widget's stop by name: the text is searched in Entur's stop register (through the API) after a
 * short pause in typing, and choosing a result stores its id and name.
 */
@Component({
  selector: 'ns-transit-stop',
  imports: [FormsModule, TranslocoDirective],
  template: `
    <div class="stop" *transloco="let t">
      <label for="transit-stop">{{ t('studio.transit.stop') }}</label>
      @if (current(); as name) {
        <p class="current">{{ t('studio.transit.chosen', { name }) }}</p>
      }
      @if (enabled()) {
        <input id="transit-stop" type="search" autocomplete="off" [placeholder]="t('studio.transit.search')"
          [ngModel]="query()" (ngModelChange)="type($event)" />
        @if (results().length) {
          <ul role="listbox" [attr.aria-label]="t('studio.transit.results')">
            @for (s of results(); track s.id) {
              <li><button type="button" (click)="choose(s)"><strong>{{ s.name }}</strong>
                @if (s.locality) { <small>{{ s.locality }}</small> }</button></li>
            }
          </ul>
        } @else if (searched() && query().trim().length >= 2) {
          <small class="muted">{{ t('studio.transit.none') }}</small>
        }
      } @else {
        <small class="muted">{{ t('widgets.status.transit_off') }}</small>
      }
      @if (error(); as key) {
        <small class="problem" role="alert">{{ t(key) }}</small>
      }
    </div>
  `,
  styles: `
    .stop { display: flex; flex-direction: column; gap: 6px; }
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
export class TransitStop {
  private readonly api = inject(SourcesApi);
  private timer: ReturnType<typeof setTimeout> | null = null;

  /** The name of the stop chosen now, if any. */
  readonly current = input<string | null>(null);

  /** Whether the site administrator has turned transit on. */
  readonly enabled = input(true);

  /** Emitted with the chosen stop. */
  readonly chosen = output<ChosenStop>();

  /** The search text. */
  protected readonly query = signal('');

  /** The stops found. */
  protected readonly results = signal<Stop[]>([]);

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
   * Chooses a stop and clears the search.
   * @param s The stop.
   */
  protected choose(s: Stop): void {
    this.chosen.emit({ stopPlaceId: s.id, stopName: s.name });
    this.query.set('');
    this.results.set([]);
  }

  private async search(text: string): Promise<void> {
    this.error.set(null);
    try {
      const stops = await this.api.stops(text);
      if (this.query().trim() !== text) return; // the person typed on; a newer search follows
      this.results.set(stops);
      this.searched.set(true);
    } catch (e) {
      this.error.set(errorKey(e));
    }
  }
}
