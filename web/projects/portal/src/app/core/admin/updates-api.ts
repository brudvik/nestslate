import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** Where an update stands, as the updater reports it. */
export type UpdatePhase =
  | 'Idle' | 'Checking' | 'Downloading' | 'Verifying' | 'BackingUp' | 'Installing' | 'Starting' | 'Done' | 'Failed' | 'RolledBack';

/** NestSlate's updates, as Admin shows them. */
export interface UpdateView {
  /** The release this server runs (`0.0.0` for a development build). */
  running: string;
  /** The newest release the updater found, or `null` before it has checked. */
  latest: string | null;
  /** Whether the latest release is newer than the running one. */
  available: boolean;
  /** The release's page on GitHub. */
  notesUrl: string | null;
  /** When the updater last asked GitHub. */
  checkedAtUtc: string | null;
  /** Where an update stands. */
  phase: UpdatePhase;
  /** An error key (`update.*`) from the last update. */
  error: string | null;
  /** Whether the updater has reported in lately; without it, updates are manual. */
  updaterRunning: boolean;
  /** `windows-iis` or `linux-systemd`. */
  platform: string | null;
}

/** Phases in which an update is under way and the page should keep asking. */
export const UPDATE_RUNNING: readonly UpdatePhase[] = ['Checking', 'Downloading', 'Verifying', 'BackingUp', 'Installing', 'Starting'];

/**
 * NestSlate Admin › Updates (`/api/admin/updates`). NestSlate does not update itself: it asks the updater, a separate
 * service, which installs only releases signed with NestSlate's release key.
 */
@Injectable({ providedIn: 'root' })
export class UpdatesApi {
  private readonly http = inject(HttpClient);

  /** Where updates stand. */
  status(): Promise<UpdateView> {
    return firstValueFrom(this.http.get<UpdateView>('/api/admin/updates'));
  }

  /** Asks the updater to look for a new release now. */
  check(): Promise<void> {
    return firstValueFrom(this.http.post<void>('/api/admin/updates/check', {}));
  }

  /** Asks the updater to install a release; it must be the latest. */
  install(version: string): Promise<void> {
    return firstValueFrom(this.http.post<void>('/api/admin/updates/install', { version }));
  }
}
