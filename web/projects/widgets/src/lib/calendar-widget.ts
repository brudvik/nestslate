import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { CalendarData, CalendarEvent, dayLabel, localDate, localeTag, todayIn } from './widget-data';
import { CALENDAR_COLORS } from './widget-kind';

/** Events of one day, for the template. */
interface Day {
  /** `yyyy-MM-dd`. */
  date: string;
  /** «Today», «Tomorrow» or the weekday. */
  label: string;
  /** The day's events. */
  events: CalendarEvent[];
}

/**
 * The calendar widget: upcoming events grouped by day, with times in the family's time zone. Several calendars can be
 * combined in one widget; then each event carries a dot in its calendar's colour and a legend at the top names them. Events that have ended
 * drop off by themselves (the list is recomputed every minute), and only as many as fit the tile are shown.
 */
@Component({
  selector: 'nsw-calendar-widget',
  imports: [TranslocoPipe],
  template: `
    @if (combined()) {
      <ul class="legend">
        @for (c of data().calendars; track $index) {
          <li><span class="dot" [style.background]="color($index)"></span>{{ c.name }}</li>
        }
      </ul>
    }
    @if (days().length === 0) {
      <div class="empty">
        <svg viewBox="0 0 24 24" aria-hidden="true"><rect x="3.5" y="5" width="17" height="15.5" rx="3" /><path d="M3.5 10h17M8 3v4M16 3v4" /></svg>
        <p>{{ 'widgets.noEvents' | transloco }}</p>
      </div>
    }
    @for (day of days(); track day.date) {
      <section>
        <h4>{{ day.label }}</h4>
        <ul>
          @for (e of day.events; track $index) {
            <li>
              <span class="time">
                @if (combined()) { <span class="dot" [style.background]="color(e.calendar ?? 0)"></span> }
                {{ e.allDay ? ('widgets.allDay' | transloco) : time(e.start) }}
              </span>
              <span class="title">{{ e.title }}</span>
              @if (e.location && width() >= 4) { <span class="where">{{ e.location }}</span> }
            </li>
          }
        </ul>
      </section>
    }
  `,
  styles: `
    :host { display: flex; flex-direction: column; height: 100%; overflow: hidden; }
    section + section { margin-top: 0.6em; }
    h4 { display: flex; align-items: center; gap: 0.6em; margin: 0 0 0.3em; font-size: 0.66em; font-weight: 800;
      letter-spacing: 0.08em; text-transform: uppercase; color: var(--ns-calendar); }
    h4::after { content: ''; flex: 1; height: 1px; background: color-mix(in srgb, var(--ns-dark-text) 9%, transparent); }
    ul { list-style: none; margin: 0; padding: 0; display: grid; gap: 0.2em; }
    li { display: grid; grid-template-columns: 4.2em 1fr; column-gap: 0.5em; }
    :host(.combined) li { grid-template-columns: 5em 1fr; }
    .time { font-variant-numeric: tabular-nums; color: color-mix(in srgb, var(--ns-dark-text) 70%, transparent); }
    .title { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font-weight: 600; }
    .where { grid-column: 2; font-size: 0.75em; opacity: 0.7; }
    .empty { flex: 1; display: grid; place-content: center; justify-items: center; gap: 0.5em; text-align: center;
      color: color-mix(in srgb, var(--ns-dark-text) 55%, transparent); }
    .empty p { margin: 0; max-width: 16em; font-size: 0.85em; }
    .empty svg { width: 2.2em; height: 2.2em; fill: none; stroke: var(--ns-calendar); stroke-width: 1.5; stroke-linecap: round; opacity: 0.75; }
    .legend { display: flex; flex-wrap: wrap; gap: 0.2em 0.9em; margin-bottom: 0.45em; font-size: 0.72em;
      color: color-mix(in srgb, var(--ns-dark-text) 80%, transparent); }
    .legend li { display: flex; align-items: center; gap: 0.35em; }
    .dot { display: inline-block; flex: none; width: 0.6em; height: 0.6em; border-radius: 50%; margin-right: 0.3em; }
    .legend .dot { margin-right: 0; }
  `,
  host: { '[class.combined]': 'combined()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CalendarWidget {
  /** The events. */
  readonly data = input.required<CalendarData>();

  /** Tile width in columns: places appear from 4. */
  readonly width = input(3);

  /** Tile height in rows: about two events fit per row. */
  readonly height = input(3);

  /** The family's time zone. */
  readonly timeZone = input<string | null | undefined>(null);

  /** The family's language. */
  readonly locale = input<string | null | undefined>('nb');

  /** Whether several calendars are combined: then each event shows its calendar's colour, and a legend names them. */
  protected readonly combined = computed(() => (this.data().calendars?.length ?? 0) > 1);

  private readonly transloco = inject(TranslocoService);
  private readonly now = signal(new Date());

  private readonly timeFormat = computed(() =>
    new Intl.DateTimeFormat(localeTag(this.locale()), { hour: '2-digit', minute: '2-digit', timeZone: this.timeZone() ?? undefined }));

  /** Upcoming events grouped by day, capped to what fits. */
  protected readonly days = computed<Day[]>(() => {
    const now = this.now();
    const today = todayIn(this.timeZone(), now);
    // The legend of a combined calendar takes about one line.
    let room = Math.max(2, this.height() * 2 - 1 - (this.combined() ? 1 : 0));
    const days: Day[] = [];
    for (const e of this.data().events) {
      if (room <= 0) break;
      const ended = e.allDay ? e.end < today : new Date(e.end) <= now;
      if (ended) continue;
      // An all-day event that started earlier belongs under today.
      const start = localDate(e.start, this.timeZone());
      const date = start < today ? today : start;
      let day = days.find(d => d.date === date);
      if (!day) {
        day = { date, label: dayLabel(date, today, this.locale(), k => this.transloco.translate(k)), events: [] };
        days.push(day);
        room--;
      }
      day.events.push(e);
      room--;
    }
    return days.sort((a, b) => a.date.localeCompare(b.date));
  });

  constructor() {
    const tick = setInterval(() => this.now.set(new Date()), 60_000);
    inject(DestroyRef).onDestroy(() => clearInterval(tick));
  }

  /**
   * A calendar's colour.
   * @param index Its place in the widget.
   * @returns The colour.
   */
  protected color(index: number): string {
    return CALENDAR_COLORS[index] ?? CALENDAR_COLORS[0];
  }

  /**
   * The start time of a timed event.
   * @param start UTC time.
   * @returns For example «17:00».
   */
  protected time(start: string): string {
    return this.timeFormat().format(new Date(start));
  }
}
