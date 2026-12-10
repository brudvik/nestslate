import { Injectable, inject, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { DeviceStore, StoredDevice } from './device-store';
import { DisplayApi, DisplayBoard, DisplayStatus, PairingStarted, describeDevice } from './display-api';

/** What the display shows. */
export type Phase = 'starting' | 'pairing' | 'paired' | 'offline';

/** How often to ask the server as a backstop to SignalR, in milliseconds. */
const POLL_MS = 30_000;

/** How long to wait after a failed contact before trying again, in milliseconds. */
const RETRY_MS = 15_000;

/**
 * NestSlate Connect on the display: get a code, wait for a family member to approve it, show the board, and start
 * over the moment access is revoked. SignalR brings `paired` and `revoked` at once; a slow poll catches anything
 * missed, and the server re-checks the token on every call either way.
 */
@Injectable({ providedIn: 'root' })
export class DisplayStateService {
  private readonly api = inject(DisplayApi);
  private readonly store = inject(DeviceStore);
  private hub: HubConnection | null = null;
  private hubToken: string | null = null;
  private timer: ReturnType<typeof setTimeout> | null = null;

  /** What to show. */
  readonly phase = signal<Phase>('starting');

  /** The code and link while waiting for approval. */
  readonly pairing = signal<PairingStarted | null>(null);

  /** Who the display belongs to, once paired. */
  readonly device = signal<DisplayStatus | null>(null);

  /** The board to draw once paired, or `null` when none is chosen yet. */
  readonly board = signal<DisplayBoard | null>(null);

  /** Whether a paired display is showing remembered data because the server cannot be reached. */
  readonly stale = signal(false);

  /** Starts (or restarts) from whatever is remembered. */
  async start(): Promise<void> {
    this.clearTimer();
    const stored = this.store.load();
    try {
      const status = await this.api.status(stored?.token ?? null);
      if (status.state === 'Paired' && stored) return this.showBoard(stored, status);
      if (status.state === 'Pairing' && stored?.pairing) return this.showCode(stored);
      await this.newCode();
    } catch {
      this.goOffline(stored);
    }
  }

  private async newCode(): Promise<void> {
    await this.disconnect();
    this.store.clear();
    const pairing = await this.api.startPairing(describeDevice(navigator.userAgent));
    const stored: StoredDevice = { token: pairing.token, pairing };
    this.store.save(stored);
    await this.showCode(stored);
  }

  private async showCode(stored: StoredDevice): Promise<void> {
    this.pairing.set(stored.pairing!);
    this.device.set(null);
    this.phase.set('pairing');
    await this.connect(stored.token);
    // A new code when this one runs out; the poll in between catches an approval SignalR missed.
    const expiresIn = Date.parse(stored.pairing!.expiresAtUtc) - Date.now();
    this.schedule(Math.max(1_000, Math.min(POLL_MS, expiresIn)));
  }

  private async showBoard(stored: StoredDevice, status: DisplayStatus): Promise<void> {
    if (status.tokenDue) stored = await this.renewToken(stored);
    const board = await this.api.board(stored.token);
    this.store.save({ token: stored.token, paired: status, board });
    this.board.set(board);
    this.device.set(status);
    this.stale.set(false);
    this.pairing.set(null);
    this.phase.set('paired');
    await this.connect(stored.token);
    this.schedule(POLL_MS);
  }

  /**
   * Swaps in a new token: stored first, then used once so the server retires the old one. If anything fails on the
   * way, the old token still works and the next poll tries again.
   * @param stored What is remembered.
   * @returns What is remembered now.
   */
  private async renewToken(stored: StoredDevice): Promise<StoredDevice> {
    try {
      const token = await this.api.renewToken(stored.token);
      const renewed = { ...stored, token };
      this.store.save(renewed);
      await this.api.status(token);
      return renewed;
    } catch {
      return stored;
    }
  }

  private goOffline(stored: StoredDevice | null): void {
    // A paired display keeps showing what it had; an unpaired one says it cannot reach NestSlate.
    if (stored?.paired) {
      this.device.set(stored.paired);
      this.board.set(stored.board ?? null);
      this.stale.set(true);
      this.phase.set('paired');
    } else {
      this.phase.set('offline');
    }
    this.schedule(RETRY_MS);
  }

  private async connect(token: string): Promise<void> {
    // Already listening with this token: keep the connection (the poll calls this every time).
    if (this.hub && this.hubToken === token && this.hub.state !== HubConnectionState.Disconnected) return;
    await this.disconnect();
    const hub = new HubConnectionBuilder()
      .withUrl('/hubs/display', { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();
    hub.on('paired', () => void this.start());
    hub.on('revoked', () => void this.revoked());
    hub.on('board', () => void this.start());
    // Closed for good (for example refused after a revoke): let the server say where we stand.
    hub.onclose(() => {
      if (this.hub === hub) this.schedule(RETRY_MS);
    });
    this.hub = hub;
    this.hubToken = token;
    try {
      await hub.start();
    } catch {
      // The poll keeps the display current until the hub is reachable.
    }
  }

  private async revoked(): Promise<void> {
    await this.disconnect();
    this.store.clear();
    this.device.set(null);
    this.board.set(null);
    await this.start();
  }

  private async disconnect(): Promise<void> {
    const hub = this.hub;
    this.hub = null;
    if (hub) await hub.stop().catch(() => undefined);
  }

  /**
   * Asks the server again shortly, instead of at the next poll: after a switch, so every widget shows what the smart
   * home now says.
   * @param ms How long to wait, in milliseconds.
   */
  refreshSoon(ms: number): void {
    if (this.phase() === 'paired') this.schedule(ms);
  }

  private schedule(ms: number): void {
    this.clearTimer();
    this.timer = setTimeout(() => void this.start(), ms);
  }

  private clearTimer(): void {
    if (this.timer) clearTimeout(this.timer);
    this.timer = null;
  }
}
