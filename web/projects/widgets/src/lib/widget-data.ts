/**
 * Data for a widget that uses a source, as NestSlate Display gets it with its board. `status` is `ok`, `waiting`,
 * `no_source`, `weather_off` or an error code (`source.denied` …); `data` may be there from an earlier fetch even
 * when the latest failed, so screens keep showing something.
 */
export interface WidgetData {
  /** Where the data stands. */
  status: string;
  /** The data in the widget's shape. */
  data?: unknown;
  /** When it was fetched (ISO 8601). */
  fetchedAtUtc?: string | null;
}

/** The weather widget's data, summarised by the server from MET Norway. */
export interface WeatherData {
  /** The weather now. */
  now: { temperature: number; symbol?: string | null; windSpeed: number; precipitation?: number | null };
  /** The next hours. */
  hours: { time: string; temperature: number; symbol?: string | null; precipitation?: number | null }[];
  /** The next days. */
  days: { date: string; min: number; max: number; symbol?: string | null }[];
}

/** One calendar event. Timed events have UTC times, all-day events dates (last day inclusive). */
export interface CalendarEvent {
  /** The summary. */
  title: string;
  /** Start: `…Z` or `yyyy-MM-dd`. */
  start: string;
  /** End, in the same format. */
  end: string;
  /** Whether it lasts whole days. */
  allDay: boolean;
  /** Where, if given. */
  location?: string | null;
}

/** The calendar widget's data. */
export interface CalendarData {
  /** Events, sorted by start. */
  events: CalendarEvent[];
}

/** The waste widget's data. */
export interface WasteData {
  /** Upcoming pickups, sorted by date. */
  pickups: { title: string; date: string }[];
}

/**
 * The translation key for a status, under `widgets.status`: dots become underscores, so `source.denied` is
 * `widgets.status.source_denied`.
 * @param status The status.
 * @returns The key.
 */
export function statusKey(status: string): string {
  return `widgets.status.${status.replace(/\./g, '_')}`;
}

/**
 * Today's date in a time zone, as `yyyy-MM-dd`.
 * @param timeZone IANA time zone, or the browser's.
 * @param now The current time.
 * @returns The date.
 */
export function todayIn(timeZone: string | null | undefined, now = new Date()): string {
  return new Intl.DateTimeFormat('en-CA', { timeZone: timeZone ?? undefined, year: 'numeric', month: '2-digit', day: '2-digit' }).format(now);
}

/**
 * Whole days from one date to another (`yyyy-MM-dd`).
 * @param from The first date.
 * @param to The second date.
 * @returns The days between; negative when `to` is earlier.
 */
export function daysBetween(from: string, to: string): number {
  return Math.round((Date.parse(`${to}T00:00:00Z`) - Date.parse(`${from}T00:00:00Z`)) / 86_400_000);
}

/**
 * The date of an event start in a time zone, as `yyyy-MM-dd`.
 * @param start `…Z` or `yyyy-MM-dd`.
 * @param timeZone The family's time zone.
 * @returns The date.
 */
export function localDate(start: string, timeZone: string | null | undefined): string {
  return start.length === 10 ? start : todayIn(timeZone, new Date(start));
}

/**
 * The BCP 47 tag for the family's language.
 * @param locale `nb` or `en`.
 * @returns `nb-NO` or `en-GB`.
 */
export function localeTag(locale: string | null | undefined): string {
  return locale === 'en' ? 'en-GB' : 'nb-NO';
}

/**
 * A day label: «today», «tomorrow» (translation keys) or the weekday and date.
 * @param date The date, `yyyy-MM-dd`.
 * @param today Today, `yyyy-MM-dd`.
 * @param locale The family's language.
 * @param t Translates a key.
 * @returns The label.
 */
export function dayLabel(date: string, today: string, locale: string | null | undefined, t: (key: string) => string): string {
  const diff = daysBetween(today, date);
  if (diff === 0) return t('widgets.today');
  if (diff === 1) return t('widgets.tomorrow');
  return new Intl.DateTimeFormat(localeTag(locale), { weekday: 'long', day: 'numeric', month: 'short', timeZone: 'UTC' })
    .format(new Date(`${date}T12:00:00Z`));
}
