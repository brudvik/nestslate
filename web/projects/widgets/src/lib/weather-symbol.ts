/**
 * MET Norway's weather symbols (`partlycloudy_day`, `heavyrainshowers_night` …) reduced to what NestSlate shows: an
 * emoji that reads at a distance and a translation key under `widgets.symbol` for the words. The emoji are text, so
 * no image files are needed.
 */
const GROUPS: readonly (readonly [RegExp, string, string])[] = [
  [/thunder/, '⛈️', 'thunder'],
  [/sleet/, '🌨️', 'sleet'],
  [/snow/, '❄️', 'snow'],
  [/heavyrain/, '🌧️', 'heavyrain'],
  [/lightrainshowers|rainshowers/, '🌦️', 'showers'],
  [/rain/, '🌧️', 'rain'],
  [/fog/, '🌫️', 'fog'],
  [/^cloudy/, '☁️', 'cloudy'],
  [/partlycloudy/, '⛅', 'partlycloudy'],
  [/fair/, '🌤️', 'fair'],
  [/clearsky/, '☀️', 'clearsky'],
];

/**
 * The emoji and translation key for a MET symbol code.
 * @param code The symbol code, or nothing.
 * @returns The emoji and the key (`widgets.symbol.unknown` when not recognised).
 */
export function weatherSymbol(code: string | null | undefined): { icon: string; key: string } {
  const night = code?.endsWith('_night') ?? false;
  for (const [pattern, icon, name] of GROUPS) {
    if (code && pattern.test(code)) {
      return { icon: night && (name === 'clearsky' || name === 'fair') ? '🌙' : icon, key: `widgets.symbol.${name}` };
    }
  }
  return { icon: '🌡️', key: 'widgets.symbol.unknown' };
}

/** Every key {@link weatherSymbol} can return, so a test can check both languages have them. */
export const WEATHER_SYMBOL_KEYS: readonly string[] = [...GROUPS.map(([, , name]) => `widgets.symbol.${name}`), 'widgets.symbol.unknown'];
