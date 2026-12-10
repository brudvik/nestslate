import { DEFAULT_POWER_RATES, powerPlan, pricePaid } from './power-plan';

/** What a household pays under each plan, from the site's rates. */
describe('power plans', () => {
  const rates = { supportThresholdNok: 0.77, supportShare: 0.9, norgesprisNok: 0.4 };

  it('takes strømstøtte off only above the threshold', () => {
    expect(pricePaid(0.5, 'support', rates)).toBeCloseTo(0.5);
    expect(pricePaid(1.77, 'support', rates)).toBeCloseTo(0.87);
  });

  it('charges Norgespris whatever the spot price', () => {
    expect(pricePaid(2.5, 'norgespris', rates)).toBe(0.4);
    expect(pricePaid(2.5, 'norgespris', { ...rates, norgesprisNok: 0.45 })).toBe(0.45);
  });

  it('falls back to the spot price and the default rates', () => {
    expect(powerPlan('nonsense')).toBe('spot');
    expect(pricePaid(1.2, powerPlan(undefined))).toBe(1.2);
    expect(pricePaid(1.77, 'support')).toBeCloseTo(1.77 - DEFAULT_POWER_RATES.supportShare);
  });
});
