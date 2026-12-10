import { inNight, minuteOfDay } from './night';

/** Night may run past midnight, and the time of day is read in the display's own time zone. */
describe('night', () => {
  it('knows night over midnight and within one day', () => {
    expect(inNight(23 * 60, 22 * 60, 6 * 60)).toBe(true);
    expect(inNight(5 * 60 + 59, 22 * 60, 6 * 60)).toBe(true);
    expect(inNight(6 * 60, 22 * 60, 6 * 60)).toBe(false);
    expect(inNight(12 * 60, 22 * 60, 6 * 60)).toBe(false);
    expect(inNight(3 * 60, 60, 5 * 60)).toBe(true);
    expect(inNight(5 * 60, 60, 5 * 60)).toBe(false);
  });

  it('reads the time of day in a time zone', () => {
    const noonUtc = new Date(Date.UTC(2026, 11, 10, 12, 30));
    expect(minuteOfDay(noonUtc, 'UTC')).toBe(12 * 60 + 30);
    expect(minuteOfDay(noonUtc, 'Europe/Oslo')).toBe(13 * 60 + 30);
  });
});
