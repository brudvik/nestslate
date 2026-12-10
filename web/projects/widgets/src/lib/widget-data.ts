import type { PowerRates } from './power-plan';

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
  /** Today's sunrise and sunset (UTC), or that the sun stays down (`night`) or up (`day`) all day; missing if MET could not tell. */
  sun?: { rise?: string | null; set?: string | null; polar?: 'day' | 'night' } | null;
  /** MET's weather warnings in force or coming, the most serious first; missing if MET could not be asked. */
  alerts?: WeatherAlert[] | null;
  /** Air quality now and the worst of the next twelve hours; missing outside MET's forecast area. */
  air?: AirQuality | null;
}

/** A weather warning (farevarsel). */
export interface WeatherAlert {
  /** MET's kind of warning, such as `wind`, `snow` or `rainFlood`. */
  event: string;
  /** How serious. */
  color: 'yellow' | 'orange' | 'red';
  /** When it ends (UTC), if known. */
  endsUtc?: string | null;
}

/** The classes used by luftkvalitet.info. */
export type AirLevel = 'low' | 'moderate' | 'high' | 'veryHigh';

/** Air quality for the widget's place. */
export interface AirQuality {
  /** Now. */
  now: AirLevel;
  /** The worst of the next twelve hours. */
  peak: AirLevel;
  /** When the worst hour starts (UTC). */
  peakUtc: string;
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
  /** Which of the widget's calendars it is from (index in {@link CalendarData.calendars}). */
  calendar?: number;
}

/** The calendar widget's data: one or more calendars combined. */
export interface CalendarData {
  /** The calendars, in the order chosen in Studio. */
  calendars?: { name: string }[];
  /** Events of all of them, sorted by start. */
  events: CalendarEvent[];
}

/** The waste widget's data. */
export interface WasteData {
  /** Upcoming pickups, sorted by date. */
  pickups: { title: string; date: string }[];
}

/** One power price period: UTC start and end, NOK per kWh without VAT. */
export interface PowerPrice {
  /** Start, UTC. */
  start: string;
  /** End, UTC. */
  end: string;
  /** NOK per kWh without VAT. */
  nok: number;
}

/** The power widget's data: today's and (after about 13:00) tomorrow's spot prices for one area. */
export interface PowerData {
  /** NO1–NO5. */
  area: string;
  /** The prices, in time order. */
  prices: PowerPrice[];
  /** The site's rates for strømstøtte and Norgespris. */
  rates?: PowerRates;
}

/** One departure from a stop. */
export interface Departure {
  /** Line number or name, for example «31» or «L2». */
  line: string;
  /** `bus`, `rail`, `tram`, `metro`, `water` … */
  mode: string;
  /** Where it goes. */
  destination: string;
  /** Timetabled time, UTC. */
  aimed: string;
  /** Expected time (real time when known), UTC. */
  expected: string;
  /** Whether `expected` comes from real-time data. */
  realtime: boolean;
  /** Whether it is cancelled. */
  cancelled: boolean;
  /** Platform or stop letter, if any. */
  platform?: string | null;
}

/** The transit widget's data. */
export interface TransitData {
  /** The stop's name. */
  stop: string;
  /** Departures, by expected time. */
  departures: Departure[];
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

/**
 * A whole number in the family's language: Norwegian uses a true minus sign and a space between thousands.
 * @param value The number.
 * @param locale The family's language.
 * @returns The number as text, never «-0».
 */
export function wholeNumber(value: number, locale: string | null | undefined): string {
  return new Intl.NumberFormat(localeTag(locale), { maximumFractionDigits: 0 }).format(Math.round(value) || 0);
}
