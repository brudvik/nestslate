/**
 * A date as `yyyy-MM-dd` in the browser's own calendar.
 * @param d The date.
 * @returns The text.
 */
export function isoDate(d: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

/**
 * The seven days of a week, Monday first.
 * @param anyDay A day in the week.
 * @returns The days, `yyyy-MM-dd`.
 */
export function weekOf(anyDay: Date): string[] {
  const monday = new Date(anyDay.getFullYear(), anyDay.getMonth(), anyDay.getDate() - ((anyDay.getDay() + 6) % 7));
  return Array.from({ length: 7 }, (_, i) => isoDate(new Date(monday.getFullYear(), monday.getMonth(), monday.getDate() + i)));
}

/**
 * The ISO week number, as Norwegian calendars show it.
 * @param day A day, `yyyy-MM-dd`.
 * @returns The week number.
 */
export function weekNumber(day: string): number {
  const d = new Date(`${day}T12:00:00Z`);
  d.setUTCDate(d.getUTCDate() + 3 - ((d.getUTCDay() + 6) % 7));
  const firstThursday = new Date(Date.UTC(d.getUTCFullYear(), 0, 4));
  return 1 + Math.round((d.getTime() - firstThursday.getTime()) / 86_400_000 / 7 - 3 / 7 + ((firstThursday.getUTCDay() + 6) % 7) / 7);
}
