import { weekNumber, weekOf } from './week';

/** Weeks start on Monday and carry ISO week numbers, as Norwegian calendars do. */
describe('week', () => {
  it('finds the Monday-first week of a day', () => {
    expect(weekOf(new Date(2026, 11, 11))).toEqual(['2026-12-07', '2026-12-08', '2026-12-09', '2026-12-10', '2026-12-11', '2026-12-12', '2026-12-13']);
    expect(weekOf(new Date(2026, 11, 13))[0]).toBe('2026-12-07');
  });

  it('numbers weeks as ISO 8601', () => {
    expect(weekNumber('2026-12-07')).toBe(50);
    expect(weekNumber('2026-01-01')).toBe(1);
    expect(weekNumber('2027-01-01')).toBe(53);
  });
});
