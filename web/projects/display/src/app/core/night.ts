import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { DisplayStateService } from './display-state.service';

/** How often the time of day is checked: night starts and ends on the minute. */
const CHECK_MS = 30_000;

/**
 * Whether a time of day falls in the night, which may run past midnight (22:00–06:00) or not (01:00–05:00).
 * @param minute Minutes after midnight now.
 * @param start Night starts.
 * @param end Night ends (not included).
 * @returns Whether it is night.
 */
export function inNight(minute: number, start: number, end: number): boolean {
  return start < end ? minute >= start && minute < end : minute >= start || minute < end;
}

/**
 * Minutes after midnight at a moment, in a time zone.
 * @param now The moment.
 * @param timeZone An IANA time zone, or nothing for the browser's.
 * @returns The minutes.
 */
export function minuteOfDay(now: Date, timeZone: string | null | undefined): number {
  const parts = new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit', hourCycle: 'h23', timeZone: timeZone ?? undefined })
    .formatToParts(now);
  const value = (type: string) => Number(parts.find((p) => p.type === type)?.value ?? 0);
  return value('hour') * 60 + value('minute');
}

/**
 * The display's night: what it should do right now, from the night setting chosen in the portal and the time of day
 * in the display's time zone. `Dim` darkens the board, `Clock` shows only a dim clock; outside the night hours, or
 * with night off, it is `Off`.
 */
@Injectable({ providedIn: 'root' })
export class NightWatch {
  private readonly state = inject(DisplayStateService);
  private readonly now = signal(new Date());

  /** What to do now. */
  readonly mode = computed<'Off' | 'Dim' | 'Clock'>(() => {
    const night = this.state.device()?.night;
    if (!night || night.mode === 'Off') return 'Off';
    const minute = minuteOfDay(this.now(), this.state.device()?.timeZone);
    return inNight(minute, night.startMinute, night.endMinute) ? night.mode : 'Off';
  });

  constructor() {
    const timer = setInterval(() => this.now.set(new Date()), CHECK_MS);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }
}
