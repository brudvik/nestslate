import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { PowerWidget } from './power-widget';
import { TransitWidget } from './transit-widget';

const langs = { nb: { widgets: { transitInfo: { now: 'nå', minutes: '{{ minutes }} min', cancelled: 'Innstilt', late: 'forsinket' } } } };

/** An ISO time a number of minutes from now. */
function inMinutes(m: number): string {
  return new Date(Date.now() + m * 60_000).toISOString();
}

/** Tests the power price and departure widgets. */
describe('power and transit widgets', () => {
  beforeEach(() => TestBed.configureTestingModule({
    imports: [TranslocoTestingModule.forRoot({ langs, preloadLangs: true, translocoConfig: { defaultLang: 'nb', availableLangs: ['nb'] } })],
  }));

  it('shows the price now with VAT, and without it in NO4', () => {
    const prices = [0, 1, 2, 3].map((h) => ({ start: inMinutes(h * 60 - 30), end: inMinutes(h * 60 + 30), nok: h === 0 ? 1 : 2 }));
    const fixture = TestBed.createComponent(PowerWidget);
    fixture.componentRef.setInput('data', { area: 'NO1', prices });
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.price')!.textContent).toBe('125');
    expect(el.querySelectorAll('.bars li').length).toBe(4);
    expect(el.querySelector('.bars li')!.classList).toContain('current');
    expect(el.textContent).toContain('widgets.powerInfo.cheap');

    fixture.componentRef.setInput('data', { area: 'NO4', prices });
    fixture.detectChanges();
    expect(el.querySelector('.price')!.textContent).toBe('100');
  });

  it('counts down soon departures and marks late and cancelled ones', () => {
    const fixture = TestBed.createComponent(TransitWidget);
    fixture.componentRef.setInput('data', { stop: 'Jernbanetorget', departures: [
      { line: '0', mode: 'bus', destination: 'Gått', aimed: inMinutes(-5), expected: inMinutes(-2), realtime: true, cancelled: false },
      { line: '31', mode: 'bus', destination: 'Tonsenhagen', aimed: inMinutes(0.2), expected: inMinutes(0.5), realtime: true, cancelled: false },
      { line: '37', mode: 'bus', destination: 'Helsfyr', aimed: inMinutes(1), expected: inMinutes(4.5), realtime: true, cancelled: false },
      { line: 'L2', mode: 'rail', destination: 'Ski', aimed: inMinutes(6), expected: inMinutes(6), realtime: false, cancelled: true },
    ] });
    fixture.detectChanges();
    const rows = [...(fixture.nativeElement as HTMLElement).querySelectorAll('li')];
    expect(rows.length).toBe(3);
    expect(rows[0].querySelector('.when')!.textContent).toContain('nå');
    expect(rows[1].querySelector('.when')!.textContent).toContain('4 min');
    expect(rows[1].textContent).toContain('forsinket');
    expect(rows[2].classList).toContain('cancelled');
    expect(rows[2].textContent).toContain('Innstilt');
  });
});
