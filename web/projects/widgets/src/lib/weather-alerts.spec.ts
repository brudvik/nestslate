import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { WeatherAlerts } from './weather-alerts';

const langs = {
  nb: {
    widgets: {
      alerts: { until: 'til {{ time }}', events: { wind: 'Vind', other: 'Farevarsel' } },
      air: { now: 'Luft: {{ level }}', later: 'Luft: {{ level }} {{ time }}', levels: { moderate: 'moderat', high: 'høy forurensning' } },
    },
  },
};

/** Warnings show their name and colour, unknown kinds a general name; air quality only when it is not low. */
describe('WeatherAlerts', () => {
  beforeEach(() => TestBed.configureTestingModule({
    imports: [WeatherAlerts, TranslocoTestingModule.forRoot({ langs, preloadLangs: true, translocoConfig: { defaultLang: 'nb', availableLangs: ['nb'] } })],
  }));

  it('names warnings, falls back for unknown kinds and stops at the limit', () => {
    const fixture = TestBed.createComponent(WeatherAlerts);
    fixture.componentRef.setInput('alerts', [
      { event: 'wind', color: 'orange', endsUtc: '2026-12-11T05:00:00Z' },
      { event: 'somethingNew', color: 'yellow' },
      { event: 'rain', color: 'yellow' },
    ]);
    fixture.componentRef.setInput('timeZone', 'Europe/Oslo');
    fixture.detectChanges();
    const items = [...(fixture.nativeElement as HTMLElement).querySelectorAll('li')];
    expect(items).toHaveLength(2);
    expect(items[0].classList).toContain('orange');
    expect(items[0].textContent).toContain('Vind');
    expect(items[0].textContent).toContain('06:00');
    expect(items[1].textContent).toContain('Farevarsel');
  });

  it('shows air quality only when it gets worse than low', () => {
    const fixture = TestBed.createComponent(WeatherAlerts);
    fixture.componentRef.setInput('air', { now: 'low', peak: 'low', peakUtc: '2026-12-10T17:00:00Z' });
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('ul')).toBeNull();

    fixture.componentRef.setInput('air', { now: 'high', peak: 'high', peakUtc: '2026-12-10T17:00:00Z' });
    fixture.detectChanges();
    expect(el.querySelector('.air')!.textContent!.trim()).toBe('Luft: høy forurensning');
  });
});
