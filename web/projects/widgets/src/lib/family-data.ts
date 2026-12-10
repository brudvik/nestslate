/** A message on the family's screens, newest first. */
export interface FamilyMessage {
  /** The message. */
  text: string;
  /** Who posted it, or nothing when they have left the family. */
  author?: string | null;
  /** When, UTC. */
  postedAtUtc: string;
  /** When it no longer holds (UTC), or nothing to keep it until removed. */
  expiresAtUtc?: string | null;
}

/** How long a passed message is still shown, as passed, as the server keeps it. */
export const MESSAGE_KEPT_AFTER_EXPIRY_MS = 24 * 60 * 60 * 1000;

/** The messages widget's data. */
export interface MessagesData {
  /** The newest messages. */
  messages: FamilyMessage[];
}

/** A birthday or countdown, as stored; the widget works out when it next comes. */
export interface FamilyOccasion {
  /** Whose birthday, or what is coming. */
  name: string;
  /** Birthday (every year) or countdown (one date). */
  kind: 'birthday' | 'countdown';
  /** Month, 1–12. */
  month: number;
  /** Day of the month. */
  day: number;
  /** Birth year (optional) or the countdown's year. */
  year?: number | null;
}

/** The occasions widget's data. */
export interface OccasionsData {
  /** The family's occasions. */
  occasions: FamilyOccasion[];
}

/** An occasion's next time, from a given day. */
export interface UpcomingOccasion {
  /** Its name. */
  name: string;
  /** Birthday or countdown. */
  kind: 'birthday' | 'countdown';
  /** The date, `yyyy-MM-dd`. */
  date: string;
  /** Days until it, 0 today. */
  days: number;
  /** The age turned that day, for birthdays with a birth year. */
  age: number | null;
}

/**
 * When each occasion next comes, soonest first: birthdays this year or next (29 February on the 28th in other
 * years), countdowns only until their day has passed.
 * @param occasions The occasions.
 * @param today Today in the family's time zone, `yyyy-MM-dd`.
 * @returns The upcoming ones.
 */
export function upcomingOccasions(occasions: readonly FamilyOccasion[], today: string): UpcomingOccasion[] {
  const [y, m, d] = today.split('-').map(Number);
  const start = Date.UTC(y, m - 1, d);
  const iso = (t: number) => new Date(t).toISOString().slice(0, 10);
  const on = (year: number, o: FamilyOccasion) => {
    const last = new Date(Date.UTC(year, o.month, 0)).getUTCDate();
    return Date.UTC(year, o.month - 1, Math.min(o.day, last));
  };
  const result: UpcomingOccasion[] = [];
  for (const o of occasions) {
    let when: number;
    let age: number | null = null;
    if (o.kind === 'countdown') {
      if (!o.year) continue;
      when = on(o.year, o);
      if (when < start) continue;
    } else {
      when = on(y, o);
      if (when < start) when = on(y + 1, o);
      if (o.year) age = new Date(when).getUTCFullYear() - o.year;
    }
    result.push({ name: o.name, kind: o.kind, date: iso(when), days: Math.round((when - start) / 86_400_000), age });
  }
  return result.sort((a, b) => a.days - b.days || a.name.localeCompare(b.name));
}

/** The shopping widget's data: what is left on the list. */
export interface ShoppingData {
  /** The list's name. */
  name: string;
  /** Items left to buy. */
  remaining: number;
  /** Items on the list, bought ones included. */
  total: number;
  /** What is left, in the order added (the first ones, when there are many). */
  items: string[];
}

/** One person's part of a task list, or the tasks for anyone (no name). */
export interface TaskProgress {
  /** The member's name, or nothing for tasks anyone can do. */
  name?: string | null;
  /** Tasks done. */
  done: number;
  /** Tasks in all. */
  total: number;
  /** The next task not done, or nothing when all are done. */
  next?: string | null;
  /** Stars earned this week (since Monday); nothing for tasks anyone can do. */
  stars?: number | null;
}

/** The task widget's data: each member's progress. */
export interface TasksData {
  /** The list's name. */
  name: string;
  /** Members by name, then the tasks for anyone. */
  people: TaskProgress[];
}
