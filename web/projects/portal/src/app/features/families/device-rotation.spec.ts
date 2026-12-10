import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { ConnectedDevice } from '../../core/devices/devices-api';
import { DeviceRotation, RotationSetting } from './device-rotation';

const device: ConnectedDevice = {
  id: 'd', name: 'Gang', pairedBy: 'Kari', pairedAtUtc: '', lastSeenUtc: '', canRevoke: true, dashboardId: 'main', locale: null, timeZone: null,
  night: { mode: 'Off', startMinute: 0, endMinute: 0 }, rotation: [], rotationSeconds: 60, sharedSpace: false, allowControl: false,
};
const board = (id: string, name: string) => ({ id, name, widgetCount: 1, deviceCount: 0, updatedAtUtc: '' });

/** Boards come on in the order they are ticked, the main board is not offered, and at most four can be ticked. */
describe('DeviceRotation', () => {
  it('sends the ticked boards in order with the chosen time', () => {
    TestBed.configureTestingModule({ imports: [DeviceRotation, TranslocoTestingModule.forRoot({ langs: { nb: {} } })] });
    const fixture = TestBed.createComponent(DeviceRotation);
    fixture.componentRef.setInput('device', device);
    fixture.componentRef.setInput('boards', ['main', 'a', 'b', 'c', 'e', 'f'].map((id) => board(id, id.toUpperCase())));
    const saved: RotationSetting[] = [];
    fixture.componentInstance.saved.subscribe((r) => saved.push(r));
    fixture.detectChanges();

    const boxes = () => [...(fixture.nativeElement as HTMLElement).querySelectorAll<HTMLInputElement>('input[type=checkbox]')];
    expect(boxes()).toHaveLength(5);
    for (const i of [1, 0, 2, 3]) {
      boxes()[i].click();
      fixture.detectChanges();
    }
    expect(boxes()[4].disabled).toBe(true);

    const c = fixture.componentInstance as unknown as { seconds: { set(v: number): void }; save(): void };
    c.seconds.set(30);
    c.save();
    expect(saved).toEqual([{ boards: ['b', 'a', 'c', 'e'], seconds: 30 }]);
  });
});
