import { browserLanguage } from './display-i18n';

/** Before pairing the display follows the browser: Norwegian variants to nb, English to en, else Norwegian. */
describe('browserLanguage', () => {
  it('maps Norwegian and English', () => {
    expect(browserLanguage(['nn-NO'])).toBe('nb');
    expect(browserLanguage(['en-GB', 'nb'])).toBe('en');
  });

  it('defaults to Norwegian', () => {
    expect(browserLanguage(['de-DE'])).toBe('nb');
    expect(browserLanguage([])).toBe('nb');
  });
});
