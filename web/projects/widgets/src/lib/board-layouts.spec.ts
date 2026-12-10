import { BoardLayoutView, inWindow, layoutAt, minuteIn } from './board-layouts';

/** Which layout a screen shows, by its own clock. */
describe('board layouts', () => {
  const evening: BoardLayoutView = { id: 'e', name: 'Kveld', startMinute: 17 * 60, endMinute: 22 * 60, widgets: [] };
  const night: BoardLayoutView = { id: 'n', name: 'Natt', startMinute: 22 * 60, endMinute: 6 * 60, widgets: [] };

  it('finds the layout whose window holds the minute, also past midnight', () => {
    expect(layoutAt([evening, night], 18 * 60)?.id).toBe('e');
    expect(layoutAt([evening, night], 23 * 60)?.id).toBe('n');
    expect(layoutAt([evening, night], 2 * 60)?.id).toBe('n');
    expect(layoutAt([evening, night], 12 * 60)).toBeNull();
    expect(inWindow(22 * 60, 17 * 60, 22 * 60)).toBe(false);
  });

  it('reads the minute in the screen time zone', () => {
    expect(minuteIn(new Date('2026-12-10T16:30:00Z'), 'Europe/Oslo')).toBe(17 * 60 + 30);
    expect(minuteIn(new Date('2026-12-10T23:59:00Z'), 'UTC')).toBe(23 * 60 + 59);
  });
});
