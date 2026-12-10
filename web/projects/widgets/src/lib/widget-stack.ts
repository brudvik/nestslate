import { BoardKind, BoardWidget, Cells, MIN_SIZE, fits } from './board-layout';
import { MessagesData, OccasionsData, ShoppingData, TasksData, upcomingOccasions } from './family-data';
import { CalendarData, WasteData, WidgetData, daysBetween, localDate, todayIn } from './widget-data';

/** Most cards in one stack. */
export const MAX_STACK = 4;

/** How long each card shows when several in a stack have something to show. */
export const ROTATE_MS = 15_000;

/** Days ahead an occasion counts as coming up, unless the widget says otherwise. */
export const DEFAULT_OCCASION_DAYS = 7;

/** Days ahead a pickup counts as coming up (1: today or tomorrow), unless the widget says otherwise. */
export const DEFAULT_WASTE_DAYS = 1;

/**
 * Kinds whose content can be empty: in a stack they come first when they have something, and step aside when not.
 * The others (clock, weather, power, departures) always have something and are what a stack falls back to.
 */
export const CONDITIONAL_KINDS: ReadonlySet<BoardKind> = new Set<BoardKind>(['shopping', 'tasks', 'messages', 'occasions', 'waste', 'calendar']);

/**
 * Whether two widgets cover exactly the same cells: then they form a stack.
 * @param a One widget.
 * @param b The other.
 * @returns Whether they do.
 */
export function sameCells(a: Cells, b: Cells): boolean {
  return a.x === b.x && a.y === b.y && a.width === b.width && a.height === b.height;
}

/**
 * The board's widgets as stacks: widgets on exactly the same cells together, in board order, which is their priority.
 * A widget alone is a stack of one.
 * @param widgets The board's widgets.
 * @returns The stacks.
 */
export function stacksOf(widgets: readonly BoardWidget[]): BoardWidget[][] {
  const stacks: BoardWidget[][] = [];
  for (const w of widgets) {
    const stack = stacks.find((s) => sameCells(s[0], w));
    if (stack) stack.push(w);
    else stacks.push([w]);
  }
  return stacks;
}

/**
 * The stack a widget is in.
 * @param widgets The board's widgets.
 * @param id The widget.
 * @returns Its stack, or an empty list when it is not on the board.
 */
export function stackOf(widgets: readonly BoardWidget[], id: string): BoardWidget[] {
  return stacksOf(widgets).find((s) => s.some((w) => w.id === id)) ?? [];
}

/**
 * Whether a whole stack fits on the given cells: every card's minimum size, inside the grid, clear of other widgets.
 * @param stack The stack.
 * @param cells Where it would go.
 * @param others The board's other widgets.
 * @returns Whether it fits.
 */
export function stackFits(stack: readonly BoardWidget[], cells: Cells, others: readonly Cells[]): boolean {
  return stack.every((w) => fits(w.kind, cells, others));
}

/**
 * The kinds that can be added to a stack on these cells: big enough for them, while the stack has room.
 * @param kinds The kinds offered.
 * @param cells The stack's cells.
 * @param size Cards already in the stack.
 * @returns The kinds.
 */
export function stackableKinds(kinds: readonly BoardKind[], cells: Cells, size: number): BoardKind[] {
  if (size >= MAX_STACK) return [];
  return kinds.filter((k) => cells.width >= MIN_SIZE[k].w && cells.height >= MIN_SIZE[k].h);
}

/**
 * A whole number setting, or its default.
 * @param w The widget.
 * @param key The setting.
 * @param fallback The default.
 * @returns The number.
 */
export function daysSetting(w: BoardWidget, key: string, fallback: number): number {
  const value = w.settings[key];
  return typeof value === 'number' && Number.isInteger(value) && value >= 0 ? value : fallback;
}

/**
 * Whether a widget has something to show now. Kinds outside {@link CONDITIONAL_KINDS} always do.
 * @param w The widget.
 * @param data Its data.
 * @param now The current time.
 * @param timeZone The family's time zone.
 * @returns Whether it has.
 */
export function hasContent(w: BoardWidget, data: WidgetData | undefined, now: Date, timeZone: string | null | undefined): boolean {
  if (!CONDITIONAL_KINDS.has(w.kind)) return true;
  if (!data?.data) return false;
  const today = todayIn(timeZone, now);
  switch (w.kind) {
    case 'shopping':
      return (data.data as ShoppingData).remaining > 0;
    case 'tasks':
      return (data.data as TasksData).people.some((p) => p.done < p.total);
    case 'messages':
      return (data.data as MessagesData).messages.some((m) => !m.expiresAtUtc || Date.parse(m.expiresAtUtc) > now.getTime());
    case 'occasions': {
      const within = daysSetting(w, 'withinDays', DEFAULT_OCCASION_DAYS);
      return upcomingOccasions((data.data as OccasionsData).occasions, today).some((o) => o.days <= within);
    }
    case 'waste': {
      const within = daysSetting(w, 'withinDays', DEFAULT_WASTE_DAYS);
      return (data.data as WasteData).pickups.some((p) => p.date >= today && daysBetween(today, p.date) <= within);
    }
    case 'calendar':
      return (data.data as CalendarData).events.some((e) => {
        const start = localDate(e.start, timeZone);
        // All-day ends are inclusive dates; a timed event ending exactly at midnight does not reach that day.
        const end = e.allDay ? e.end : localDate(new Date(Date.parse(e.end) - 1).toISOString(), timeZone);
        return start <= today && today <= end;
      });
    default:
      return true;
  }
}

/**
 * The cards a stack takes turns showing now: those that may be empty and have something, in priority order; when none
 * has, the ones that always have something; when there are none of those either, the last card, so a tile is never
 * blank.
 * @param stack The stack, in priority order.
 * @param data The board's data.
 * @param now The current time.
 * @param timeZone The family's time zone.
 * @returns The cards to show, at least one.
 */
export function showing(stack: readonly BoardWidget[], data: Readonly<Record<string, WidgetData>>, now: Date,
  timeZone: string | null | undefined): BoardWidget[] {
  if (stack.length < 2) return [...stack];
  const conditional = stack.filter((w) => CONDITIONAL_KINDS.has(w.kind) && hasContent(w, data[w.id], now, timeZone));
  if (conditional.length) return conditional;
  const always = stack.filter((w) => !CONDITIONAL_KINDS.has(w.kind));
  return always.length ? always : [stack[stack.length - 1]];
}
