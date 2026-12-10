import { Injectable, inject } from '@angular/core';
import { SmartHomeSwitch } from 'widgets';
import { DeviceStore } from './device-store';
import { DisplayStateService } from './display-state.service';

/** How long after a switch the board is asked for again, in milliseconds: time for the system to report it. */
const REFRESH_AFTER_MS = 2_000;

/**
 * Lets the smart-home widget switch things from this display, when a family administrator has allowed it. The board
 * says whether it may; the server checks that again, and that the thing is on this display and only an on/off switch.
 */
@Injectable({ providedIn: 'root' })
export class DisplaySmartHome implements SmartHomeSwitch {
  private readonly device = inject(DeviceStore);
  private readonly state = inject(DisplayStateService);

  /**
   * Whether this display may switch.
   * @returns Whether it may.
   */
  allowed(): boolean {
    return !!this.state.board()?.canControl;
  }

  /**
   * Switches an entity.
   * @param ref The entity.
   * @param on On or off.
   * @returns Whether the server accepted it.
   */
  async switch(ref: string, on: boolean): Promise<boolean> {
    const token = this.device.load()?.token;
    if (!token) return false;
    try {
      const response = await fetch('/api/display/smarthome/switch', {
        method: 'POST',
        headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
        body: JSON.stringify({ ref, on }),
      });
      if (response.ok) this.state.refreshSoon(REFRESH_AFTER_MS);
      return response.ok;
    } catch {
      return false;
    }
  }
}
