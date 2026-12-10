import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { PowerPlan, pricePaid } from './power-plan';
import { PowerData, PowerPrice, localeTag, wholeNumber } from './widget-data';

/** VAT on electricity; Northern Norway (NO4) is exempt. */
const VAT = 0.25;

/** A bar for the template. */
interface Bar {
  /** Start, UTC. */
  start: string;
  /** Øre per kWh, as shown. */
  ore: number;
  /** Height in percent of the tallest bar shown. */
  height: number;
  /** Whether this is the current period. */
  now: boolean;
  /** Hour label. */
  label: string;
}

/**
 * The power price widget: the price now as a large number (øre per kWh, with VAT unless turned off, after strømstøtte
 * or as Norgespris when the family has chosen so), how it compares with the rest of the day in words, and a bar for each coming hour. One series in the power colour; the current hour
 * is full strength, the rest lighter. Prices from hvakosterstrommen.no, credited as their terms ask. A wall screen has
 * no pointer, so there is no hover layer: the hour labels and the large number carry the values.
 */
@Component({
  selector: 'nsw-power-widget',
  imports: [TranslocoPipe],
  template: `
    @if (current(); as c) {
      <div class="power">
        <div class="now">
          <span class="price">{{ number(c.ore) }}</span>
          <span class="unit">{{ 'widgets.powerInfo.unit' | transloco }}</span>
          <span class="level">{{ 'widgets.powerInfo.' + level() | transloco }}</span>
          @if (plan() !== 'spot') { <span class="plan">{{ 'widgets.powerInfo.plan.' + plan() | transloco }}</span> }
        </div>
        @if (height() >= 2) {
        <ol class="bars" [attr.aria-label]="'widgets.powerInfo.coming' | transloco">
          @for (b of bars(); track b.start) {
            <li [class.current]="b.now" [title]="b.label + ': ' + b.ore">
              <span class="bar" [style.height.%]="b.height"></span>
              @if ($index % labelEvery() === 0) { <span class="hour">{{ b.label }}</span> }
            </li>
          }
        </ol>
        }
        @if (height() >= 3 && plan() !== 'norgespris' && cheapest(); as low) {
          <p class="low">{{ 'widgets.powerInfo.cheapest' | transloco: { hour: low.label, price: number(low.ore) } }}</p>
        }
        <small class="credit">{{ (height() === 1 ? 'widgets.powerInfo.creditShort' : 'widgets.powerInfo.credit') | transloco }}</small>
      </div>
    } @else {
      <p class="empty">{{ 'widgets.powerInfo.none' | transloco }}</p>
    }
  `,
  styles: `
    :host { display: block; height: 100%; container-type: size; }
    .power { height: 100%; display: flex; flex-direction: column; gap: 0.4em; }
    .now { display: flex; align-items: baseline; gap: 0.3em; flex-wrap: wrap; }
    .price { font-size: min(18cqw, 30cqh); font-weight: 800; line-height: 1; font-variant-numeric: tabular-nums; }
    .unit { color: color-mix(in srgb, var(--ns-dark-text) 70%, transparent); }
    .level { margin-left: 0.4em; padding: 0.1em 0.55em; border-radius: 999px; font-size: 0.7em;
      background: color-mix(in srgb, var(--ns-coral) 16%, transparent); color: color-mix(in srgb, var(--ns-dark-text) 72%, transparent); }
    .plan { margin-left: 0.4em; font-size: 0.7em; color: color-mix(in srgb, var(--ns-dark-text) 60%, transparent); }
    .bars { flex: 1; min-height: 2.2em; list-style: none; margin: 0; padding: 0 0 1.1em; display: flex; align-items: flex-end; gap: 2px; }
    .bars li { position: relative; flex: 1; height: 100%; display: flex; align-items: flex-end; }
    .bar { width: 100%; min-height: 2px; border-radius: 0.2em 0.2em 0.06em 0.06em; background: color-mix(in srgb, var(--ns-coral) 30%, transparent); }
    .current .bar { background: var(--ns-coral); box-shadow: 0 0 0.8em color-mix(in srgb, var(--ns-coral) 50%, transparent); }
    .current .hour { color: var(--ns-dark-text); font-weight: 700; }
    .hour { position: absolute; top: 100%; left: 0; font-size: 0.6em; color: color-mix(in srgb, var(--ns-dark-text) 60%, transparent);
      font-variant-numeric: tabular-nums; }
    .low { margin: 0; font-size: 0.8em; }
    .credit { margin-top: auto; padding-top: 0.5em; font-size: 0.55em; opacity: 0.45; }
    .empty { margin: 0; opacity: 0.7; }
    :host(.compact) .power { flex-direction: row; align-items: center; gap: 0.6em; }
    :host(.compact) .now { flex: 1; min-width: 0; flex-wrap: nowrap; align-items: center; }
    :host(.compact) .price { font-size: min(15cqw, 72cqh); }
    :host(.compact) .unit, :host(.compact) .level { white-space: nowrap; }
    :host(.compact) .credit { margin: 0; padding: 0; align-self: flex-end; white-space: nowrap; }
  `,
  host: { '[class.compact]': 'height() === 1' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PowerWidget {
  /** The prices. */
  readonly data = input.required<PowerData>();

  /** Whether to add VAT (default on; never in NO4). */
  readonly includeVat = input(true);

  /** How the family pays: the spot price, after strømstøtte, or Norgespris. */
  readonly plan = input<PowerPlan>('spot');

  /** Tile width in columns: more hours fit in wider tiles. */
  readonly width = input(3);

  /** Tile height in rows: the cheapest hour shows from 3. */
  readonly height = input(2);

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  private readonly now = signal(new Date());

  private readonly hourFormat = computed(() =>
    new Intl.DateTimeFormat(localeTag(this.locale()), { hour: '2-digit', timeZone: this.timeZone() ?? undefined }));

  /** Prices from the current period on, in øre as shown. */
  private readonly coming = computed(() => {
    const now = this.now().toISOString();
    return this.data().prices.filter((p) => p.end > now).map((p) => ({ ...p, ore: this.ore(p) }));
  });

  /** The current period. */
  protected readonly current = computed(() => {
    const first = this.coming()[0];
    return first && first.start <= this.now().toISOString() ? first : null;
  });

  /** Bars for the coming hours, as many as fit. */
  protected readonly bars = computed<Bar[]>(() => {
    const shown = this.coming().slice(0, Math.min(24, Math.max(6, this.width() * 3)));
    const max = Math.max(1, ...shown.map((p) => p.ore));
    return shown.map((p, i) => ({
      start: p.start, ore: p.ore, now: i === 0 && this.current() !== null,
      height: Math.max(0, (p.ore / max) * 100), label: this.hourFormat().format(new Date(p.start)),
    }));
  });

  /** Label every n-th bar so the hours never crowd. */
  protected readonly labelEvery = computed(() => Math.ceil(this.bars().length / (this.width() * 2)));

  /** `cheap`, `normal` or `expensive`: the price now against the average of what is left. */
  protected readonly level = computed(() => {
    const c = this.current();
    const rest = this.coming();
    // A fixed price is neither cheap nor dear for the hour.
    if (!c || rest.length < 2 || this.plan() === 'norgespris') return 'normal';
    const avg = rest.reduce((sum, p) => sum + p.ore, 0) / rest.length;
    return c.ore < avg * 0.85 ? 'cheap' : c.ore > avg * 1.15 ? 'expensive' : 'normal';
  });

  /** The cheapest coming hour. */
  protected readonly cheapest = computed(() => {
    const low = [...this.bars()].sort((a, b) => a.ore - b.ore)[0];
    return low ? { label: low.label, ore: low.ore } : null;
  });

  constructor() {
    const tick = setInterval(() => this.now.set(new Date()), 60_000);
    inject(DestroyRef).onDestroy(() => clearInterval(tick));
  }

  /**
   * A price written in the family's language.
   * @param ore Øre.
   * @returns The text.
   */
  protected number(ore: number): string {
    return wholeNumber(ore, this.locale());
  }

  /**
   * A price in whole øre per kWh as the family pays it, with VAT where chosen and due.
   * @param p The price.
   * @returns Øre.
   */
  private ore(p: PowerPrice): number {
    const vat = this.includeVat() && this.data().area !== 'NO4' ? 1 + VAT : 1;
    return Math.round(pricePaid(p.nok, this.plan(), this.data().rates) * vat * 100);
  }
}
