import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { SMART_HOME_SWITCH, SmartHomeData, SmartHomeSwitch, SmartHomeWidget } from './smart-home-widget';

const DATA: SmartHomeData = {
  entities: [
    { ref: 'ha:light.stue', name: 'Stue', zone: null, kind: 'light', state: 'off', unit: null, switchable: true },
    { ref: 'ha:lock.dor', name: 'Dør', zone: null, kind: 'lock', state: 'locked', unit: null, switchable: false },
    { ref: 'ha:sensor.ute', name: 'Ute', zone: null, kind: 'sensor', state: '-3.5', unit: '°C', switchable: false },
  ],
};

/**
 * Builds the widget.
 * @param switcher The display's switch, or none (Studio).
 * @returns The fixture.
 */
function make(switcher?: SmartHomeSwitch) {
  TestBed.configureTestingModule({
    imports: [SmartHomeWidget, TranslocoTestingModule.forRoot({ langs: { nb: {} } })],
    providers: switcher ? [{ provide: SMART_HOME_SWITCH, useValue: switcher }] : [],
  });
  const fixture = TestBed.createComponent(SmartHomeWidget);
  fixture.componentRef.setInput('data', DATA);
  fixture.detectChanges();
  return fixture;
}

/** Shows state everywhere; only an allowed screen gets buttons, and only for switches. */
describe('SmartHomeWidget', () => {
  it('only shows when nothing may switch', () => {
    const el = make().nativeElement as HTMLElement;
    expect(el.querySelectorAll('button')).toHaveLength(0);
    expect(el.textContent).toContain('-3.5');
    expect(el.textContent).toContain('°C');
  });

  it('switches on an allowed screen and goes back if refused', async () => {
    const answer = { ok: true };
    const switcher = { allowed: () => true, switch: vi.fn(() => Promise.resolve(answer.ok)) };
    const fixture = make(switcher);
    const el = fixture.nativeElement as HTMLElement;
    const button = () => el.querySelector<HTMLButtonElement>('button')!;
    expect(el.querySelectorAll('button')).toHaveLength(1);
    button().click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(switcher.switch).toHaveBeenCalledWith('ha:light.stue', true);
    expect(button().getAttribute('aria-pressed')).toBe('true');

    answer.ok = false;
    button().click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(switcher.switch).toHaveBeenLastCalledWith('ha:light.stue', false);
    expect(button().getAttribute('aria-pressed')).toBe('true');
  });

  it('has no buttons on a screen that is not allowed', () => {
    const el = make({ allowed: () => false, switch: vi.fn() }).nativeElement as HTMLElement;
    expect(el.querySelectorAll('button')).toHaveLength(0);
  });
});
