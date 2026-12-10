import { BOARD_COLUMNS, firstFreeSpot, fits, overlaps } from './board-layout';

/** The same layout rules as the API, so Studio refuses what the server would refuse. */
describe('board layout', () => {
  it('detects overlap but not touching', () => {
    expect(overlaps({ x: 0, y: 0, width: 4, height: 4 }, { x: 3, y: 3, width: 2, height: 2 })).toBe(true);
    expect(overlaps({ x: 0, y: 0, width: 4, height: 4 }, { x: 4, y: 0, width: 2, height: 2 })).toBe(false);
  });

  it('checks grid, minimum size and others', () => {
    expect(fits('clock', { x: 10, y: 6, width: 2, height: 2 }, [])).toBe(true);
    expect(fits('clock', { x: 11, y: 0, width: 2, height: 2 }, [])).toBe(false);
    expect(fits('calendar', { x: 0, y: 0, width: 3, height: 1 }, [])).toBe(false);
    expect(fits('clock', { x: 0, y: 0, width: 2, height: 2 }, [{ x: 1, y: 1, width: 2, height: 2 }])).toBe(false);
  });

  it('finds the first free spot, or none on a full board', () => {
    expect(firstFreeSpot('clock', [{ x: 0, y: 0, width: 2, height: 2 }])).toEqual({ x: 2, y: 0, width: 2, height: 2 });
    expect(firstFreeSpot('clock', [{ x: 0, y: 0, width: BOARD_COLUMNS, height: 8 }])).toBeNull();
    // Only one free row left: a new widget falls back from its start size to its compact minimum.
    expect(firstFreeSpot('weather', [{ x: 0, y: 0, width: BOARD_COLUMNS, height: 7 }])).toEqual({ x: 0, y: 7, width: 2, height: 1 });
  });
});
