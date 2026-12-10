import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { CalendarWidget } from './calendar-widget';
import { WasteWidget } from './waste-widget';
import { WeatherWidget } from './weather-widget';
import { weatherSymbol } from './weather-symbol';
import { dayLabel, daysBetween, statusKey, todayIn, wholeNumber } from './widget-data';

const langs = { nb: { widgets: { polarNight: 'Mørketid', sunrise: 'Sol opp', sunset: 'Sol ned', today: 'I dag', tomorrow: 'I morgen', allDay: 'Hele dagen', symbol: { cloudy: 'Skyet' } } } };

/** Days a given number from today, in the browser's zone. */
function day(offset: number): string {
  return todayIn(null, new Date(Date.now() + offset * 86_400_000));
}

/** Tests the helpers and widgets that show source data. */
describe('source widgets', () => {
  beforeEach(() => TestBed.configureTestingModule({ imports: [TranslocoTestingModule.forRoot({ langs, preloadLangs: true, translocoConfig: { defaultLang: 'nb', availableLangs: ['nb'] } })] }));

  it('reads MET symbol codes', () => {
    expect(weatherSymbol('partlycloudy_day')).toEqual({ icon: '⛅', key: 'widgets.symbol.partlycloudy' });
    expect(weatherSymbol('clearsky_night').icon).toBe('🌙');
    expect(weatherSymbol('heavyrainshowersandthunder_day').key).toBe('widgets.symbol.thunder');
    expect(weatherSymbol(null).key).toBe('widgets.symbol.unknown');
  });

  it('writes numbers the way the family language does', () => {
    expect(wholeNumber(-3.4, 'nb')).toBe('\u22123');
    expect(wholeNumber(1234, 'nb')).toBe('1\u00a0234');
    expect(wholeNumber(1234, 'en')).toBe('1,234');
    expect(wholeNumber(-0.2, 'nb')).toBe('0');
  });

  it('turns statuses into keys and dates into labels', () => {
    expect(statusKey('source.denied')).toBe('widgets.status.source_denied');
    expect(daysBetween('2026-12-30', '2027-01-02')).toBe(3);
    const t = (k: string) => k;
    expect(dayLabel('2026-12-09', '2026-12-09', 'nb', t)).toBe('widgets.today');
    expect(dayLabel('2026-12-10', '2026-12-09', 'nb', t)).toBe('widgets.tomorrow');
    expect(dayLabel('2026-12-11', '2026-12-09', 'en', t)).toContain('Friday');
  });

  it('shows the weather now and hides hours in a narrow tile', () => {
    const fixture = TestBed.createComponent(WeatherWidget);
    fixture.componentRef.setInput('data', {
      now: { temperature: -0.4, symbol: 'cloudy', windSpeed: 3 },
      hours: [{ time: '2026-12-09T12:00:00Z', temperature: 1, symbol: 'cloudy' }],
      days: [],
    });
    fixture.componentRef.setInput('placeName', 'Horten');
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.temp')!.textContent).toBe('0°');
    expect(el.textContent).toContain('Skyet');
    expect(el.textContent).toContain('Horten');
    expect(el.querySelector('.hours')).toBeNull();
  });

  it('shows sunrise and sunset in a wide tile, and polar night instead', () => {
    const fixture = TestBed.createComponent(WeatherWidget);
    const base = { now: { temperature: -2, symbol: 'cloudy', windSpeed: 1 }, hours: [], days: [] };
    fixture.componentRef.setInput('data', { ...base, sun: { rise: '2026-12-10T08:05:00Z', set: '2026-12-10T14:21:00Z' } });
    fixture.componentRef.setInput('width', 4);
    fixture.componentRef.setInput('timeZone', 'Europe/Oslo');
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.sun')!.textContent!.replace(/\s+/g, ' ').trim()).toBe('09:05 15:21');

    fixture.componentRef.setInput('data', { ...base, sun: { polar: 'night' } });
    fixture.detectChanges();
    expect(el.querySelector('.sun')!.textContent).toContain('Mørketid');
  });

  it('lists upcoming events by day and drops finished ones', () => {
    const fixture = TestBed.createComponent(CalendarWidget);
    const past = new Date(Date.now() - 3_600_000).toISOString();
    fixture.componentRef.setInput('data', {
      events: [
        { title: 'Ferdig', start: past, end: past, allDay: false },
        { title: 'Hytta', start: day(-1), end: day(1), allDay: true },
        { title: 'Fotball', start: new Date(Date.now() + 2 * 86_400_000).toISOString(), end: new Date(Date.now() + 2 * 86_400_000 + 3_600_000).toISOString(), allDay: false },
      ],
    });
    fixture.detectChanges();
    const headings = [...(fixture.nativeElement as HTMLElement).querySelectorAll('h4')].map(h => h.textContent);
    const text = (fixture.nativeElement as HTMLElement).textContent!;
    expect(text).not.toContain('Ferdig');
    expect(headings[0]).toBe('I dag'); // the trip started yesterday and belongs under today
    expect(text).toContain('Hele dagen');
    expect(text).toContain('Fotball');
  });

  it('names combined calendars in a legend and marks each event with its calendar', () => {
    const fixture = TestBed.createComponent(CalendarWidget);
    const soon = (h: number) => new Date(Date.now() + h * 3_600_000).toISOString();
    fixture.componentRef.setInput('data', {
      calendars: [{ name: 'Familien' }, { name: 'Skole' }],
      events: [
        { title: 'Middag', start: soon(1), end: soon(2), allDay: false, calendar: 0 },
        { title: 'Foreldremøte', start: soon(3), end: soon(4), allDay: false, calendar: 1 },
      ],
    });
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect([...el.querySelectorAll('.legend li')].map(l => l.textContent?.trim())).toEqual(['Familien', 'Skole']);
    const dots = [...el.querySelectorAll('section .dot')].map(d => (d as HTMLElement).style.background);
    expect(dots).toEqual(['var(--ns-calendar)', 'var(--ns-weather)']);

    fixture.componentRef.setInput('data', { calendars: [{ name: 'Familien' }], events: [] });
    fixture.detectChanges();
    expect(el.querySelector('.legend')).toBeNull(); // one calendar needs no legend
  });

  it('shows the next pickup first and skips past ones', () => {
    const fixture = TestBed.createComponent(WasteWidget);
    fixture.componentRef.setInput('data', { pickups: [
      { title: 'Restavfall', date: day(-2) },
      { title: 'Papir', date: day(1) },
      { title: 'Plast', date: day(8) },
    ] });
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.next .title')!.textContent).toBe('Papir');
    expect(el.querySelector('.next .when')!.textContent).toBe('I morgen');
    expect(el.querySelector('.next')!.classList).toContain('soon');
    expect(el.textContent).not.toContain('Restavfall');
  });
});
