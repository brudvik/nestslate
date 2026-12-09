import { TestBed } from '@angular/core/testing';
import { SwUpdate } from '@angular/service-worker';
import { Subject } from 'rxjs';
import { AppUpdates } from './app-updates';
import { BurnIn, SHIFTS } from './burn-in';
import { WakeLock } from './wake-lock';

/** The display looks after itself: moves against burn-in, keeps the screen on and picks up new versions. */
describe('display upkeep', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('moves the board in a small loop', () => {
    const burnIn = TestBed.inject(BurnIn);
    for (let i = 0; i < SHIFTS.length; i++) burnIn.next();
    expect(burnIn.transform()).toBe('translate(0px, 0px)');
    burnIn.next();
    expect(burnIn.transform()).toBe('translate(3px, 1px)');
    expect(SHIFTS.every(([x, y]) => Math.abs(x) <= 4 && Math.abs(y) <= 4)).toBe(true);
  });

  it('asks for a wake lock once and releases it', async () => {
    const release = vi.fn(async () => undefined);
    const request = vi.fn(async () => ({ release, addEventListener: vi.fn() }));
    Object.defineProperty(navigator, 'wakeLock', { value: { request }, configurable: true });
    const lock = TestBed.inject(WakeLock);
    await lock.keepOn(true);
    await lock.keepOn(true);
    expect(request).toHaveBeenCalledTimes(1);
    await lock.keepOn(false);
    expect(release).toHaveBeenCalled();
    delete (navigator as { wakeLock?: unknown }).wakeLock;
  });

  it('does nothing without the service worker', () => {
    const versionUpdates = new Subject();
    TestBed.configureTestingModule({ providers: [{ provide: SwUpdate, useValue: { isEnabled: false, versionUpdates, unrecoverable: new Subject() } }] });
    TestBed.inject(AppUpdates).start();
    expect(versionUpdates.observed).toBe(false);
  });
});
