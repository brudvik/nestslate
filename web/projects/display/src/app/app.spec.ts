import { SwUpdate } from '@angular/service-worker';
import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { App } from './app';
import { DisplayStateService } from './core/display-state.service';

/** The root shows the locked screen until the display is paired, then the paired screen. */
describe('App', () => {
  const state = {
    phase: signal<'starting' | 'pairing' | 'paired' | 'offline'>('starting'),
    pairing: signal(null),
    device: signal<{ deviceName: string; familyName: string; locale: string; timeZone: string } | null>(null),
    stale: signal(false),
    board: signal(null),
    start: vi.fn(async () => undefined),
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App, TranslocoTestingModule.forRoot({ langs: { nb: {}, en: {} }, translocoConfig: { availableLangs: ['nb', 'en'], defaultLang: 'nb' } })],
      providers: [{ provide: DisplayStateService, useValue: state }, { provide: SwUpdate, useValue: { isEnabled: false } }],
    }).compileComponents();
  });

  it('starts NestSlate Connect and shows the locked screen', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    expect(state.start).toHaveBeenCalled();
    expect(fixture.nativeElement.querySelector('nsd-locked-screen')).not.toBeNull();
  });

  it('shows the paired screen once connected', () => {
    state.phase.set('paired');
    state.device.set({ deviceName: 'Kjøkken', familyName: 'Familien Berg', locale: 'nb', timeZone: 'Europe/Oslo' });
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('nsd-paired-screen')?.textContent).toContain('Familien Berg');
  });
});
