import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { WasteData, daysBetween, dayLabel, todayIn } from './widget-data';

/**
 * The waste collection widget: the next pickups from the municipality's calendar, the first one large («Paper ·
 * tomorrow») so the family remembers to put the bin out. Pickups whose day has passed drop off by themselves.
 */
@Component({
  selector: 'nsw-waste-widget',
  imports: [TranslocoPipe],
  template: `
    @let list = upcoming();
    @if (list.length === 0) {
      <p class="empty">{{ 'widgets.noPickups' | transloco }}</p>
    } @else {
      <div class="next" [class.soon]="list[0].days <= 1">
        <svg class="icon" viewBox="0 0 24 24" aria-hidden="true"><path d="M4 7h16M9.5 7V4.5h5V7M6 7l1 13h10l1-13M10 11v5M14 11v5" /></svg>
        <span class="text">
          <span class="title">{{ list[0].title }}</span>
          <span class="when">{{ list[0].label }}</span>
        </span>
      </div>
      <ul>
        @for (p of list.slice(1); track $index) {
          <li><span>{{ p.title }}</span><span class="when">{{ p.label }}</span></li>
        }
      </ul>
    }
  `,
  styles: `
    :host { display: block; height: 100%; overflow: hidden; container-type: size; }
    .next { margin-bottom: 0.5em; }
    .text { display: grid; gap: 0.1em; min-width: 0; }
    .icon { display: none; }
    .next .title { font-size: min(12cqw, 22cqh); font-weight: 800; line-height: 1.1; }
    .next.soon .when { color: var(--ns-waste); font-weight: 700; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; gap: 0.2em; }
    li { display: flex; justify-content: space-between; gap: 0.5em; }
    .when { color: color-mix(in srgb, var(--ns-dark-text) 70%, transparent); }
    .when { display: inline-block; }
    .when::first-letter { text-transform: uppercase; }
    .empty { margin: 0; opacity: 0.7; }
    :host(.compact) .next { display: flex; align-items: center; gap: 0.6em; margin: 0; height: 100%; }
    :host(.compact) .icon { display: block; flex: none; width: min(13cqw, 62cqh); height: min(13cqw, 62cqh); fill: none;
      stroke: var(--ns-waste); stroke-width: 1.6; stroke-linecap: round; stroke-linejoin: round; }
    :host(.compact) .text { gap: 0; line-height: 1.15; }
    :host(.compact) .next .title { font-size: min(8cqw, 34cqh); overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    :host(.compact) .next .when { font-size: min(5.5cqw, 22cqh); white-space: nowrap; }
    :host(.compact) ul { display: none; }
  `,
  host: { '[class.compact]': 'height() === 1' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WasteWidget {
  /** The pickups. */
  readonly data = input.required<WasteData>();

  /** Tile height in rows: more pickups fit in taller tiles. */
  readonly height = input(2);

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  private readonly transloco = inject(TranslocoService);
  private readonly now = signal(new Date());

  /** Pickups from today on, with a day label, capped to what fits. */
  protected readonly upcoming = computed(() => {
    const today = todayIn(this.timeZone(), this.now());
    return this.data().pickups
      .filter(p => p.date >= today)
      .slice(0, Math.max(2, this.height() * 2))
      .map(p => ({ title: p.title, days: daysBetween(today, p.date), label: dayLabel(p.date, today, this.locale(), k => this.transloco.translate(k)) }));
  });

  constructor() {
    const tick = setInterval(() => this.now.set(new Date()), 15 * 60_000);
    inject(DestroyRef).onDestroy(() => clearInterval(tick));
  }
}
