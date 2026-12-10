import { BoardWidget } from './board-layout';

/**
 * Another layout of a board for part of the day, for example «Kveld» from 17:00 to 22:00. A screen shows its widgets
 * instead of the board's own while its clock is within the window, in the screen's time zone.
 */
export interface BoardLayoutView {
  /** The layout. */
  id: string;
  /** Its name. */
  name: string;
  /** When it starts, minutes after midnight. */
  startMinute: number;
  /** When it ends; earlier than the start when it runs past midnight. */
  endMinute: number;
  /** Its widgets. */
  widgets: BoardWidget[];
}

/** Most layouts besides the board's own. */
export const MAX_LAYOUTS = 3;

/**
 * Whether a minute of the day is within a window that may run past midnight.
 * @param minute Minutes after midnight.
 * @param start Window start.
 * @param end Window end (exclusive).
 * @returns Whether it is.
 */
export function inWindow(minute: number, start: number, end: number): boolean {
  return start < end ? minute >= start && minute < end : minute >= start || minute < end;
}

/**
 * The layout that applies at a minute of the day: the first whose window holds it, or none (the board's own).
 * @param layouts The board's other layouts, in order.
 * @param minute Minutes after midnight in the screen's time zone.
 * @returns The layout, or `null`.
 */
export function layoutAt(layouts: readonly BoardLayoutView[] | null | undefined, minute: number): BoardLayoutView | null {
  return (layouts ?? []).find((l) => inWindow(minute, l.startMinute, l.endMinute)) ?? null;
}

/**
 * Minutes after midnight in a time zone.
 * @param now The time.
 * @param timeZone An IANA time zone, or `null` for the browser's.
 * @returns Minutes after midnight.
 */
export function minuteIn(now: Date, timeZone: string | null | undefined): number {
  const parts = new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit', hourCycle: 'h23', timeZone: timeZone ?? undefined })
    .formatToParts(now);
  const value = (type: string) => Number(parts.find((p) => p.type === type)?.value ?? 0);
  return value('hour') * 60 + value('minute');
}
