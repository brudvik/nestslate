import { expiryOf, suggestedEnd } from './message-expiry';

/** A message's end is worked out in the browser's own time. */
describe('expiryOf', () => {
  const now = new Date(2026, 11, 10, 14, 20);

  it('keeps a message without an end until removed', () => {
    expect(expiryOf('none', now)).toBeNull();
  });

  it('counts hours from now and ends today just before midnight', () => {
    expect(expiryOf('2h', now)).toEqual(new Date(2026, 11, 10, 16, 20));
    expect(expiryOf('today', now)).toEqual(new Date(2026, 11, 10, 23, 59));
  });

  it('reads a chosen day and time', () => {
    expect(expiryOf('custom', now, '2026-12-12', '18:30')).toEqual(new Date(2026, 11, 12, 18, 30));
    expect(expiryOf('custom', now, '', '18:30')).toBeNull();
  });

  it('suggests an end in the future, on the hour', () => {
    expect(suggestedEnd(now)).toEqual(new Date(2026, 11, 10, 16, 0));
    expect(suggestedEnd(new Date(2026, 11, 10, 14, 0))).toEqual(new Date(2026, 11, 10, 15, 0));
    expect(suggestedEnd(new Date(2026, 11, 10, 23, 30))).toEqual(new Date(2026, 11, 11, 1, 0));
  });
});
