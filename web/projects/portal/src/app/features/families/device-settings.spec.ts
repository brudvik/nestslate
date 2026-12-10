import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { DeviceSettingsForm } from './device-settings';

/** A display's settings start from its current values and send empty choices as «follow the family». */
describe('DeviceSettingsForm', () => {
  it('emits the settings with null for family choices', () => {
    TestBed.configureTestingModule({ imports: [DeviceSettingsForm, TranslocoTestingModule.forRoot({ langs: { nb: {} } })] });
    const fixture = TestBed.createComponent(DeviceSettingsForm);
    fixture.componentRef.setInput('device', {
      id: 'd', name: 'Hytta', pairedBy: 'Kari', pairedAtUtc: '', lastSeenUtc: '', canRevoke: true, dashboardId: null, locale: 'en', timeZone: null,
      night: { mode: 'Dim', startMinute: 23 * 60, endMinute: 6 * 60 + 30 }, rotation: [], rotationSeconds: 60, sharedSpace: false, allowControl: false,
    });
    const saved = vi.fn();
    fixture.componentInstance.saved.subscribe(saved);
    fixture.detectChanges();

    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    expect(saved).toHaveBeenCalledWith({
      name: 'Hytta', locale: 'en', timeZone: null, night: { mode: 'Dim', startMinute: 23 * 60, endMinute: 6 * 60 + 30 },
    });
    const zones = [...(fixture.nativeElement.querySelector('#device-zone-d') as HTMLSelectElement).options].map((o) => o.value);
    expect(zones).toContain('Europe/Oslo');
  });
});
