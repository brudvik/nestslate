import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** A family the approver can connect the display to. */
export interface PairingFamily {
  /** The family. */
  id: string;
  /** Its name. */
  name: string;
}

/** A display waiting to be connected, as the approver sees it. */
export interface PairingRequest {
  /** The code, to compare with the screen. */
  code: string;
  /** Browser and platform the display reported. */
  deviceInfo: string;
  /** When the code stops working. */
  expiresAtUtc: string;
  /** Why it cannot be approved, or `null`. */
  problem: string | null;
  /** My families. */
  families: PairingFamily[];
}

/** A connected display in a family. */
export interface ConnectedDevice {
  /** The device. */
  id: string;
  /** Its name. */
  name: string;
  /** Who connected it. */
  pairedBy: string;
  /** When. */
  pairedAtUtc: string;
  /** Last contact. */
  lastSeenUtc: string;
  /** Whether I may disconnect it or choose its board. */
  canRevoke: boolean;
  /** The board it shows, or `null`. */
  dashboardId: string | null;
  /** Its own language, or `null` for the family's. */
  locale: string | null;
  /** Its own time zone, or `null` for the family's. */
  timeZone: string | null;
}

/** Typed calls for NestSlate Connect: approving displays and a family's display list. */
@Injectable({ providedIn: 'root' })
export class DevicesApi {
  private readonly http = inject(HttpClient);

  /** @returns The pairing request for a code; rejects with 404 `pairing.not_found`. */
  request = (code: string): Promise<PairingRequest> =>
    firstValueFrom(this.http.get<PairingRequest>(`/api/connect/requests/${encodeURIComponent(code)}`));

  /** @returns The new device's id. */
  approve = (code: string, familyId: string, name: string): Promise<{ id: string }> =>
    firstValueFrom(this.http.post<{ id: string }>(`/api/connect/requests/${encodeURIComponent(code)}/approve`, { familyId, name }));

  /** @returns The family's connected displays. */
  list = (familyId: string): Promise<ConnectedDevice[]> =>
    firstValueFrom(this.http.get<ConnectedDevice[]>(`/api/families/${familyId}/devices`));

  /** Renames a display and sets its own language and time zone (`null` for the family's). */
  configure = (familyId: string, deviceId: string, settings: { name: string; locale: string | null; timeZone: string | null }): Promise<void> =>
    firstValueFrom(this.http.put<void>(`/api/families/${familyId}/devices/${deviceId}`, settings));

  /** Disconnects a display at once. */
  revoke = (familyId: string, deviceId: string): Promise<void> =>
    firstValueFrom(this.http.delete<void>(`/api/families/${familyId}/devices/${deviceId}`));
}
