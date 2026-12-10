/**
 * How a household pays for power, chosen per power widget in Studio, so the screen shows what the family pays rather
 * than the bare spot price.
 * - `spot`: the spot price.
 * - `support`: the spot price less strømstøtte, the state's share above a threshold.
 * - `norgespris`: a fixed price instead of the spot price; it excludes strømstøtte.
 */
export type PowerPlan = 'spot' | 'support' | 'norgespris';

/** The plans, in the order Studio offers them. */
export const POWER_PLANS: readonly PowerPlan[] = ['spot', 'support', 'norgespris'];

/**
 * The rates for strømstøtte and Norgespris, NOK per kWh without VAT. The government changes them, usually yearly; the
 * site administrator keeps them current in Admin, and the server sends them with the prices.
 */
export interface PowerRates {
  /** The state pays {@link PowerRates.supportShare} of the hourly price above this. */
  supportThresholdNok: number;
  /** Share above the threshold, 0–1. */
  supportShare: number;
  /** The fixed price. */
  norgesprisNok: number;
}

/** The rates for 2026, used only when the server sent none (an older server). */
export const DEFAULT_POWER_RATES: PowerRates = { supportThresholdNok: 0.77, supportShare: 0.9, norgesprisNok: 0.4 };

/**
 * A widget's plan, from its settings; anything unknown is the spot price.
 * @param value The `plan` setting.
 * @returns The plan.
 */
export function powerPlan(value: unknown): PowerPlan {
  return POWER_PLANS.includes(value as PowerPlan) ? (value as PowerPlan) : 'spot';
}

/**
 * What the household pays per kWh for power under a plan, without VAT (VAT is added on top, where due; strømstøtte
 * covers the VAT on its share too, so it works out the same). Grid rent and fees are not included.
 * @param spotNok The spot price, NOK per kWh without VAT.
 * @param plan The plan.
 * @param rates The rates.
 * @returns NOK per kWh without VAT.
 */
export function pricePaid(spotNok: number, plan: PowerPlan, rates: PowerRates = DEFAULT_POWER_RATES): number {
  switch (plan) {
    case 'support':
      return spotNok - rates.supportShare * Math.max(0, spotNok - rates.supportThresholdNok);
    case 'norgespris':
      return rates.norgesprisNok;
    default:
      return spotNok;
  }
}
