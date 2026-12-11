import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { localeTag, todayIn } from './widget-data';

/** One planned dinner. */
export interface MenuMeal {
  /** The day, `yyyy-MM-dd`. */
  date: string;
  /** The dinner. */
  text: string;
}

/** The weekly menu's data: dinners from yesterday to two weeks ahead. */
export interface MenuData {
  /** The dinners, by date. */
  meals: MenuMeal[];
}

/** One row in the menu. */
export interface MenuDay {
  /** The day, `yyyy-MM-dd`. */
  date: string;
  /** Whether it is today. */
  today: boolean;
  /** The dinner, or `null` when none is planned. */
  text: string | null;
}

/**
 * The days a menu shows: today and the days after, each with its dinner or none.
 * @param meals The dinners.
 * @param today Today, `yyyy-MM-dd`, in the family's time zone.
 * @param count How many days.
 * @returns The days.
 */
export function menuDays(meals: MenuMeal[], today: string, count: number): MenuDay[] {
  const byDate = new Map(meals.map((m) => [m.date, m.text]));
  const start = new Date(`${today}T12:00:00Z`);
  return Array.from({ length: count }, (_, i) => {
    const date = new Date(start.getTime() + i * 86_400_000).toISOString().slice(0, 10);
    return { date, today: i === 0, text: byDate.get(date) ?? null };
  });
}

/**
 * The weekly menu: what's for dinner today and the coming days, as the family planned it in the portal. Today stands
 * out; a day with nothing planned shows a dash, so the week reads as a week. Taller tiles show more days, up to seven.
 */
@Component({
  selector: 'nsw-menu-widget',
  imports: [TranslocoPipe],
  template: `
    <ul>
      @for (d of days(); track d.date) {
        <li [class.today]="d.today">
          <span class="day">{{ d.today ? ('widgets.today' | transloco) : weekday(d.date) }}</span>
          <span class="dish" [class.none]="!d.text">{{ d.text ?? '–' }}</span>
        </li>
      }
    </ul>
  `,
  styles: `
    :host { display: block; height: 100%; overflow: hidden; }
    ul { list-style: none; margin: 0; padding: 0; display: flex; flex-direction: column; gap: 0.25em; }
    li { display: grid; grid-template-columns: 4.2em 1fr; align-items: baseline; gap: 0.6em; padding: 0.25em 0.4em; border-radius: 0.4em; }
    .day { font-size: 0.85em; opacity: 0.7; }
    .day::first-letter { text-transform: uppercase; }
    .dish { font-weight: 600; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .dish.none { opacity: 0.35; font-weight: 400; }
    li.today { background: color-mix(in srgb, var(--ns-orange) 22%, transparent); }
    li.today .day { opacity: 1; font-weight: 700; color: var(--ns-dark-accent); }
    li.today .dish { font-size: 1.25em; white-space: normal; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MenuWidget {
  /** The dinners. */
  readonly data = input.required<MenuData>();

  /** Tile height in rows: taller tiles show more days. */
  readonly height = input(2);

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  private readonly now = signal(new Date());

  /** The days shown. */
  protected readonly days = computed(() =>
    menuDays(this.data()?.meals ?? [], todayIn(this.timeZone(), this.now()), Math.min(7, Math.max(2, this.height() * 2 - 1))));

  private readonly weekdays = computed(() => new Intl.DateTimeFormat(localeTag(this.locale()), { weekday: 'short', timeZone: 'UTC' }));

  constructor() {
    const timer = setInterval(() => this.now.set(new Date()), 60_000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  /**
   * The short weekday of a date.
   * @param date `yyyy-MM-dd`.
   * @returns Such as «tir.».
   */
  protected weekday(date: string): string {
    return this.weekdays().format(new Date(`${date}T12:00:00Z`));
  }
}
