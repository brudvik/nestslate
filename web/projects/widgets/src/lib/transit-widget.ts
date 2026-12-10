import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { Departure, TransitData, localeTag } from './widget-data';

/** A departure for the template. */
interface Row {
  /** The departure. */
  d: Departure;
  /** Minutes until it leaves, or `null` when shown as a clock time. */
  minutes: number | null;
  /** Clock time, for departures more than 15 minutes away. */
  clock: string;
  /** Whether it runs at least two minutes late. */
  late: boolean;
}

/**
 * The transit widget: the next departures from a stop, from Entur in real time. Soon departures count down in
 * minutes («now», «4 min»), later ones show the clock time; timetable-only times are marked «approx.», late ones
 * «late», cancelled ones are struck through with «cancelled», so nothing is told by colour alone.
 */
@Component({
  selector: 'nsw-transit-widget',
  imports: [TranslocoPipe],
  template: `
    <h4>{{ data().stop }}</h4>
    @if (rows().length === 0) {
      <p class="empty">{{ 'widgets.transitInfo.none' | transloco }}</p>
    }
    <ul>
      @for (r of rows(); track r.d.line + r.d.aimed + r.d.destination) {
        <li [class.cancelled]="r.d.cancelled">
          <span class="line">{{ r.d.line }}</span>
          <span class="to">{{ r.d.destination }}
            @if (r.d.platform && width() >= 4) { <small>· {{ 'widgets.transitInfo.platform' | transloco: { platform: r.d.platform } }}</small> }
          </span>
          <span class="when">
            @if (r.d.cancelled) {
              {{ 'widgets.transitInfo.cancelled' | transloco }}
            } @else {
              @if (!r.d.realtime) { <small>{{ 'widgets.transitInfo.approx' | transloco }}</small> }
              {{ r.minutes === null ? r.clock : r.minutes === 0 ? ('widgets.transitInfo.now' | transloco) : ('widgets.transitInfo.minutes' | transloco: { minutes: r.minutes }) }}
              @if (r.late) { <small class="late">{{ 'widgets.transitInfo.late' | transloco }}</small> }
            }
          </span>
        </li>
      }
    </ul>
    <small class="credit">{{ 'widgets.transitInfo.credit' | transloco }}</small>
  `,
  styles: `
    :host { display: flex; flex-direction: column; height: 100%; overflow: hidden; }
    h4 { margin: 0 0 0.35em; font-size: 0.85em; font-weight: 700; }
    /* One grid for all rows (subgrid), so every line badge is as wide as the widest and the times line up. */
    ul { flex: 1; min-height: 0; overflow: hidden; list-style: none; margin: 0; padding: 0; display: grid; align-content: start;
      grid-template-columns: auto minmax(0, 1fr) auto; column-gap: 0.5em; }
    li { padding: 0.28em 0; }
    li + li { border-top: 1px solid color-mix(in srgb, var(--ns-dark-text) 7%, transparent); }
    li { grid-column: 1 / -1; display: grid; grid-template-columns: subgrid; align-items: center; }
    .line { justify-self: stretch; min-width: 2.4em; padding: 0.12em 0.4em; border-radius: 0.35em; font-variant-numeric: tabular-nums; text-align: center; font-weight: 800;
      background: var(--ns-indigo); color: var(--ns-white); }
    .to { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .when { font-weight: 700; font-variant-numeric: tabular-nums; text-align: right; white-space: nowrap; }
    small { font-weight: 400; font-size: 0.7em; opacity: 0.75; }
    .late { color: var(--ns-orange); opacity: 1; }
    .cancelled .to, .cancelled .line { text-decoration: line-through; opacity: 0.6; }
    .empty { margin: 0; opacity: 0.7; }
    .credit { margin-top: auto; padding-top: 0.5em; font-size: 0.55em; opacity: 0.45; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TransitWidget {
  /** The stop and its departures. */
  readonly data = input.required<TransitData>();

  /** Tile width in columns: platforms show from 4. */
  readonly width = input(3);

  /** Tile height in rows: about two departures fit per row. */
  readonly height = input(3);

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  private readonly now = signal(new Date());

  private readonly clockFormat = computed(() =>
    new Intl.DateTimeFormat(localeTag(this.locale()), { hour: '2-digit', minute: '2-digit', timeZone: this.timeZone() ?? undefined }));

  /** Departures not yet gone, as many as fit. */
  protected readonly rows = computed<Row[]>(() => {
    const now = this.now().getTime();
    return this.data().departures
      .filter((d) => Date.parse(d.expected) > now - 30_000)
      .slice(0, Math.max(3, this.height() * 2 - 2))
      .map((d) => {
        const minutes = Math.max(0, Math.floor((Date.parse(d.expected) - now) / 60_000));
        return {
          d, minutes: minutes <= 15 ? minutes : null, clock: this.clockFormat().format(new Date(d.expected)),
          late: Date.parse(d.expected) - Date.parse(d.aimed) >= 120_000,
        };
      });
  });

  constructor() {
    const tick = setInterval(() => this.now.set(new Date()), 15_000);
    inject(DestroyRef).onDestroy(() => clearInterval(tick));
  }
}
