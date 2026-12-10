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
        <span class="title">{{ list[0].title }}</span>
        <span class="when">{{ list[0].label }}</span>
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
    .next { display: grid; gap: 0.1em; margin-bottom: 0.5em; }
    .next .title { font-size: min(12cqw, 22cqh); font-weight: 800; line-height: 1.1; }
    .next.soon .when { color: var(--ns-waste); font-weight: 700; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; gap: 0.2em; }
    li { display: flex; justify-content: space-between; gap: 0.5em; }
    .when { color: color-mix(in srgb, var(--ns-dark-text) 70%, transparent); text-transform: capitalize; }
    .empty { margin: 0; opacity: 0.7; }
    :host(.compact) .next { display: flex; align-items: baseline; gap: 0.6em; margin: 0; height: 100%; }
    :host(.compact) .next .title { font-size: min(10cqw, 55cqh); overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    :host(.compact) .next .when { white-space: nowrap; }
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
