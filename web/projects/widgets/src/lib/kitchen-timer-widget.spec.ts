import { TestBed } from '@angular/core/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { KitchenTimerWidget, timerPresets, timerText } from './kitchen-timer-widget';
import { KitchenTimers, RING_MS, TIMERS_STORAGE_KEY } from './kitchen-timers';

/** The kitchen timer: presets, time text, and a timer that starts, rings, and is remembered. */
describe('KitchenTimerWidget', () => {
  const store = new Map<string, string>();
  beforeEach(() => {
    store.clear();
    vi.stubGlobal('localStorage', { getItem: (k: string) => store.get(k) ?? null, setItem: (k: string, v: string) => store.set(k, v) });
    vi.useFakeTimers();
  });
  afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
  });

  it('formats time left and reads presets', () => {
    expect(timerText(65_000)).toBe('1:05');
    expect(timerText(3_600_000 + 61_000)).toBe('1:01:01');
    expect(timerPresets([10, 3, 3, 7, 'x'])).toEqual([10, 3]);
    expect(timerPresets(undefined)).toEqual([3, 5, 10, 15]);
  });

  it('starts from a preset, rings when done, and stops on Done', async () => {
    TestBed.configureTestingModule({ imports: [KitchenTimerWidget, TranslocoTestingModule.forRoot({ langs: { nb: {} } })] });
    const fixture = TestBed.createComponent(KitchenTimerWidget);
    fixture.componentRef.setInput('id', 'w1');
    fixture.componentRef.setInput('settings', { presets: [1, 5], label: 'Egg' });
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.label')!.textContent).toBe('Egg');
    el.querySelector<HTMLButtonElement>('.buttons button')!.click();
    vi.advanceTimersByTime(1_000);
    fixture.detectChanges();
    expect(el.querySelector('.time')!.textContent).toBe('0:59');
    expect(JSON.parse(localStorage.getItem(TIMERS_STORAGE_KEY)!)['w1'].endsAt).toBeGreaterThan(0);

    vi.advanceTimersByTime(60_000);
    fixture.detectChanges();
    expect(el.querySelector('.ringing')).not.toBeNull();
    el.querySelector<HTMLButtonElement>('.done')!.click();
    fixture.detectChanges();
    expect(el.querySelector('.ringing')).toBeNull();
    expect(TestBed.inject(KitchenTimers).state('w1').endsAt).toBeNull();
  });

  it('stops ringing by itself after a minute', () => {
    const timers = TestBed.inject(KitchenTimers);
    timers.start('w2', 1_000);
    vi.advanceTimersByTime(1_500);
    expect(timers.state('w2').ringingSince).not.toBeNull();
    vi.advanceTimersByTime(RING_MS + 500);
    expect(timers.state('w2').ringingSince).toBeNull();
  });
});
