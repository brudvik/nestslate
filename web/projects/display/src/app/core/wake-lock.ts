import { DOCUMENT } from '@angular/common';
import { DestroyRef, Injectable, inject } from '@angular/core';

/** The part of the Screen Wake Lock API the display uses. */
interface WakeLockApi {
  /** Asks to keep the screen on. */
  request(type: 'screen'): Promise<{ release(): Promise<void>; addEventListener(type: 'release', listener: () => void): void }>;
}

/**
 * Keeps a tablet's screen on while the board shows (Screen Wake Lock API). Browsers drop the lock whenever the page
 * is hidden, so it is asked for again each time the page becomes visible. Browsers without the API (most TVs, which
 * never sleep anyway) are left alone.
 */
@Injectable({ providedIn: 'root' })
export class WakeLock {
  private readonly document = inject(DOCUMENT);
  private wanted = false;
  private held: { release(): Promise<void> } | null = null;

  constructor() {
    const onVisible = () => {
      if (this.wanted && this.document.visibilityState === 'visible') void this.acquire();
    };
    this.document.addEventListener('visibilitychange', onVisible);
    inject(DestroyRef).onDestroy(() => this.document.removeEventListener('visibilitychange', onVisible));
  }

  /**
   * Keeps the screen on (`true`) or lets it sleep again (`false`).
   * @param on Whether the screen should stay on.
   */
  async keepOn(on: boolean): Promise<void> {
    this.wanted = on;
    if (on) await this.acquire();
    else await this.release();
  }

  private async acquire(): Promise<void> {
    const api = (this.document.defaultView?.navigator as Navigator & { wakeLock?: WakeLockApi } | undefined)?.wakeLock;
    if (!api || this.held) return;
    try {
      const lock = await api.request('screen');
      this.held = lock;
      lock.addEventListener('release', () => {
        if (this.held === lock) this.held = null;
      });
    } catch {
      // Refused (battery saver, not visible): asked for again when the page becomes visible.
    }
  }

  private async release(): Promise<void> {
    const lock = this.held;
    this.held = null;
    await lock?.release().catch(() => undefined);
  }
}
