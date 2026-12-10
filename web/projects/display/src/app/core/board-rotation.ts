import { BoardWidget, layoutAt, minuteIn } from 'widgets';
import { DisplayBoard } from './display-api';

/** Where a rotating display is: which board, of how many, and when the next one comes. */
export interface RotationState {
  /** The board on screen now, counted from 0 (the main board). */
  index: number;
  /** How many boards take turns; 1 without a rotation. */
  count: number;
  /** The widgets to draw: the board's layout for this time of day, or its own. */
  widgets: BoardWidget[];
  /** Milliseconds until the next board, or `null` without a rotation. */
  nextInMs: number | null;
}

/**
 * Which board a display shows now. The turn is worked out from the clock, not from when the screen started, so
 * screens side by side change together and a screen that reloads picks up where the others are. Each board then
 * picks its layout for the time of day, as without a rotation.
 * @param board The display's board, with its rotation.
 * @param now The current time.
 * @param timeZone The display's time zone, for layouts.
 * @returns The board to show now.
 */
export function rotationAt(board: DisplayBoard | null | undefined, now: Date, timeZone?: string | null): RotationState {
  if (!board) return { index: 0, count: 1, widgets: [], nextInMs: null };
  const pages = [board, ...(board.rotation ?? [])];
  const period = Math.max(10, board.rotationSeconds ?? 60) * 1000;
  const rotating = pages.length > 1;
  const index = rotating ? Math.floor(now.getTime() / period) % pages.length : 0;
  const page = pages[index];
  const layout = layoutAt(page.layouts, minuteIn(now, timeZone));
  return {
    index,
    count: pages.length,
    widgets: layout?.widgets ?? page.widgets,
    nextInMs: rotating ? period - (now.getTime() % period) : null,
  };
}
