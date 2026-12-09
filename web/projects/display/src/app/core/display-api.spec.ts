import { describeDevice } from './display-api';

/** The approver sees a coarse description of the display, enough to notice a swapped QR code. */
describe('describeDevice', () => {
  it('names browser and platform', () => {
    expect(describeDevice('Mozilla/5.0 (Linux; Android 14; SM-X200) AppleWebKit/537.36 Chrome/131.0 Safari/537.36')).toBe('Chrome · Android');
    expect(describeDevice('Mozilla/5.0 (iPad; CPU OS 18_0 like Mac OS X) AppleWebKit/605.1.15 Version/18.0 Safari/604.1')).toBe('Safari · iOS');
    expect(describeDevice('Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0 Safari/537.36 Edg/131.0')).toBe('Edge · Windows');
  });

  it('falls back to a generic name', () => {
    expect(describeDevice('something')).toBe('Browser');
  });
});
