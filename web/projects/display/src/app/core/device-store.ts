import { Injectable } from '@angular/core';
import { DisplayBoard, DisplayStatus, PairingStarted } from './display-api';

/** What the display remembers between reloads. */
export interface StoredDevice {
  /** The device token. */
  token: string;
  /** The code being shown, while waiting for approval (the server keeps only its hash). */
  pairing?: PairingStarted;
  /** The last status while paired, so the board can show while the server is unreachable. */
  paired?: DisplayStatus;
  /** The last board, so it keeps showing while the server is unreachable. */
  board?: DisplayBoard | null;
}

const KEY = 'nestslate.display';

/**
 * Keeps the device token in this browser's `localStorage`. The token reads one family's board and nothing else;
 * revoking it in the portal makes it worthless, and the display forgets it as soon as it hears.
 */
@Injectable({ providedIn: 'root' })
export class DeviceStore {
  /** @returns What is remembered, or `null`. */
  load(): StoredDevice | null {
    try {
      const stored = JSON.parse(localStorage.getItem(KEY) ?? 'null') as StoredDevice | null;
      return stored && typeof stored.token === 'string' ? stored : null;
    } catch {
      return null;
    }
  }

  /**
   * Remembers the device.
   * @param device What to remember.
   */
  save(device: StoredDevice): void {
    try {
      localStorage.setItem(KEY, JSON.stringify(device));
    } catch {
      // Not remembered: the display pairs again after a reload.
    }
  }

  /** Forgets the token, for example when it was revoked. */
  clear(): void {
    try {
      localStorage.removeItem(KEY);
    } catch {
      // Nothing to forget.
    }
  }
}
