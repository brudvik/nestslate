import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { OccasionsData, upcomingOccasions } from './family-data';
import { localeTag, todayIn } from './widget-data';

/**
 * The occasions widget: the family's next birthdays and countdowns, the soonest first and largest («Emma turns 10 ·
 * in 3 days»). Worked out on the screen from today's date in the family's time zone, so it turns over at midnight by
 * itself.
 */
@Component({
  selector: 'nsw-occasions-widget',
  imports: [TranslocoPipe],
  template: `
    @let list = shown();
    @if (list.length === 0) {
      <p class="empty">{{ 'widgets.noOccasions' | transloco }}</p>
    } @else {
      <ul>
        @for (o of list; track $index) {
          <li [class.today]="o.days === 0">
            <span class="icon" aria-hidden="true">{{ o.kind === 'birthday' ? '🎂' : '⏳' }}</span>
            <span class="what">
              <span class="name">{{ o.title }}</span>
              <span class="when">{{ o.when }}</span>
            </span>
            @if (o.days > 0) { <span class="days">{{ o.days }}</span> }
          </li>
        }
      </ul>
    }
  `,
  styles: `
    :host { display: block; height: 100%; overflow: hidden; container-type: size; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; gap: 0.5em; }
    li { display: grid; grid-template-columns: auto 1fr auto; align-items: center; gap: 0.6em; }
    li:first-child .name { font-size: 1.25em; font-weight: 700; }
    .icon { font-size: 1.3em; }
    .what { display: grid; min-width: 0; line-height: 1.2; }
    .name { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .when { font-size: 0.8em; color: color-mix(in srgb, var(--ns-dark-text) 65%, transparent); }
    .when::first-letter { text-transform: uppercase; }
    .days { font-size: 1.2em; font-weight: 800; font-variant-numeric: tabular-nums; color: var(--ns-dark-accent); }
    li.today .when { color: var(--ns-dark-accent); font-weight: 700; }
    .empty { margin: 0; opacity: 0.7; }
    :host(.compact) ul { height: 100%; align-content: center; }
    :host(.compact) li:first-child .name { font-size: min(7cqw, 30cqh); }
    :host(.compact) .icon, :host(.compact) .days { font-size: min(8cqw, 34cqh); }
    :host(.compact) .when { font-size: min(4.5cqw, 18cqh); }
  `,
  host: { '[class.compact]': 'height() === 1' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OccasionsWidget {
  /** The occasions. */
  readonly data = input.required<OccasionsData>();

  /** Tile height in rows: more occasions fit in taller tiles. */
  readonly height = input(2);

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  private readonly transloco = inject(TranslocoService);
  private readonly now = signal(new Date());

  /** The next occasions that fit, with a title («Emma turns 10») and when («in 3 days · Friday 12 Dec»). */
  protected readonly shown = computed(() => {
    const today = todayIn(this.timeZone(), this.now());
    const date = new Intl.DateTimeFormat(localeTag(this.locale()), { weekday: 'long', day: 'numeric', month: 'short', timeZone: 'UTC' });
    const t = (key: string, params?: Record<string, unknown>) => this.transloco.translate(key, params);
    return upcomingOccasions(this.data().occasions, today).slice(0, this.height() === 1 ? 1 : this.height() * 2 - 1).map((o) => ({
      ...o,
      title: o.age !== null ? t('widgets.turns', { name: o.name, age: o.age }) : o.name,
      when: o.days === 0 ? t('widgets.today') : o.days === 1 ? t('widgets.tomorrow') : date.format(new Date(`${o.date}T12:00:00Z`)),
    }));
  });

  constructor() {
    const timer = setInterval(() => this.now.set(new Date()), 60_000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }
}
