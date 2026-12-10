import { TestBed } from '@angular/core/testing';
import { DeviceStore, StoredDevice } from './device-store';
import { DisplayApi, DisplayStatus, PairingStarted } from './display-api';
import { DisplayStateService } from './display-state.service';

vi.mock('@microsoft/signalr', () => {
  class FakeHub {
    state = 'Connected';
    on = vi.fn();
    onclose = vi.fn();
    start = vi.fn(async () => undefined);
    stop = vi.fn(async () => undefined);
  }
  class HubConnectionBuilder {
    withUrl() { return this; }
    withAutomaticReconnect() { return this; }
    configureLogging() { return this; }
    build() { return new FakeHub(); }
  }
  return { HubConnectionBuilder, HubConnectionState: { Disconnected: 'Disconnected' }, LogLevel: { Warning: 3 } };
});

/** The display's state machine: new code when it has none, the board once paired, offline when unreachable. */
describe('DisplayStateService', () => {
  const pairing: PairingStarted = { sessionId: 's', code: 'ABCD-EFGH', link: 'http://x/connect/ABCD-EFGH', token: 't',
    expiresAtUtc: new Date(Date.now() + 300_000).toISOString() };
  let saved: StoredDevice | null;
  let status: () => Promise<DisplayStatus>;

  beforeEach(() => {
    vi.useFakeTimers();
    saved = null;
    TestBed.configureTestingModule({
      providers: [
        { provide: DisplayApi, useValue: { startPairing: vi.fn(async () => pairing), status: vi.fn(() => status()), board: vi.fn(async () => null),
          renewToken: vi.fn(async () => 'renewed') } },
        { provide: DeviceStore, useValue: { load: () => saved, save: (d: StoredDevice) => (saved = d), clear: () => (saved = null) } },
      ],
    });
  });

  afterEach(() => vi.useRealTimers());

  it('asks for a code when it has no token', async () => {
    status = async () => ({ state: 'Unknown' });
    const state = TestBed.inject(DisplayStateService);
    await state.start();
    expect(state.phase()).toBe('pairing');
    expect(state.pairing()?.code).toBe('ABCD-EFGH');
    expect(saved?.token).toBe('t');
  });

  it('shows the board when the token is paired', async () => {
    saved = { token: 't' };
    status = async () => ({ state: 'Paired', deviceName: 'Kjøkken', familyName: 'Familien Berg' });
    const state = TestBed.inject(DisplayStateService);
    await state.start();
    expect(state.phase()).toBe('paired');
    expect(state.device()?.familyName).toBe('Familien Berg');
    expect(saved?.paired?.deviceName).toBe('Kjøkken');
  });

  it('swaps in a new token when its token is due', async () => {
    saved = { token: 't' };
    status = async () => ({ state: 'Paired', tokenDue: saved?.token === 't' });
    const state = TestBed.inject(DisplayStateService);
    await state.start();
    expect(state.phase()).toBe('paired');
    expect(saved?.token).toBe('renewed');
  });

  it('starts over with a new code when revoked', async () => {
    saved = { token: 'old', paired: { state: 'Paired' } };
    status = async () => ({ state: 'Revoked' });
    const state = TestBed.inject(DisplayStateService);
    await state.start();
    expect(state.phase()).toBe('pairing');
    expect(saved?.token).toBe('t');
  });

  it('keeps showing a paired board while the server is unreachable', async () => {
    saved = { token: 't', paired: { state: 'Paired', familyName: 'Familien Berg' } };
    status = async () => { throw new Error('offline'); };
    const state = TestBed.inject(DisplayStateService);
    await state.start();
    expect(state.phase()).toBe('paired');
    expect(state.stale()).toBe(true);
  });
});
