import { pickLanguage } from './language.service';

/** Tests for choosing the starting language. */
describe('pickLanguage', () => {
  it('prefers a saved choice', () => {
    expect(pickLanguage('en', ['nb-NO'])).toBe('en');
  });

  it('maps Norwegian variants to nb', () => {
    expect(pickLanguage(null, ['nn-NO'])).toBe('nb');
    expect(pickLanguage(null, ['no'])).toBe('nb');
  });

  it('uses English when the browser prefers it', () => {
    expect(pickLanguage(null, ['en-GB', 'nb'])).toBe('en');
  });

  it('falls back to Norwegian', () => {
    expect(pickLanguage('de', ['de-DE', 'fr'])).toBe('nb');
  });
});
