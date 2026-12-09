import { DOCUMENT } from '@angular/common';
import { DestroyRef, Injectable, inject } from '@angular/core';
import { SwUpdate } from '@angular/service-worker';

/** How often a display asks whether a new version of NestSlate Display is out, in milliseconds. */
export const UPDATE_CHECK_MS = 60 * 60_000;

/**
 * Keeps wall screens on the newest NestSlate Display without anyone touching them: the service worker is asked for
 * updates every hour, and when a new version is ready the page reloads into it. The board and token are in local
 * storage, so the reload is a short blink. Does nothing where the service worker is off (development).
 */
@Injectable({ providedIn: 'root' })
export class AppUpdates {
  private readonly updates = inject(SwUpdate);
  private readonly document = inject(DOCUMENT);
  private readonly destroyRef = inject(DestroyRef);

  /** Starts watching for updates. */
  start(): void {
    if (!this.updates.isEnabled) return;
    const subscription = this.updates.versionUpdates.subscribe((event) => {
      if (event.type === 'VERSION_READY') this.document.location.reload();
    });
    // A broken cache (for example a deleted file) cannot be recovered in place: start fresh.
    const broken = this.updates.unrecoverable.subscribe(() => this.document.location.reload());
    const timer = setInterval(() => void this.updates.checkForUpdate().catch(() => false), UPDATE_CHECK_MS);
    this.destroyRef.onDestroy(() => {
      subscription.unsubscribe();
      broken.unsubscribe();
      clearInterval(timer);
    });
  }
}
